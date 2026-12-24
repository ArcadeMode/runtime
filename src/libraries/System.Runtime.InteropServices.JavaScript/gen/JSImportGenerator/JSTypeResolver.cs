// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;

namespace Microsoft.Interop.JavaScript
{
    // Resolves the type of a parameter or a return value and its JSMarshalAs annotation to the node that describes how it is marshaled, or to the reason that it cannot be.
    // It knows nothing about the parameter or the generators: a node is only built for a type that the generator marshals, so whoever reads one can rely on it.
    // The annotation is a tree like the type: the JS type, and the annotations of the element, the result or the arguments. A type with children resolves each of them the same way.
    // Each resolver first rejects what can never fit its type, then reads its own annotation, then resolves its children and returns the failure of the first that has one.
    internal static class JSTypeResolver
    {
        public static JSTypeResolution Resolve(JSTypeInfo typeInfo, JSTypeAnnotation annotation)
        {
            return typeInfo switch
            {
                JSSimpleTypeInfo simpleTypeInfo => ResolveSimple(simpleTypeInfo, annotation.Type),
                // a symbol that cannot be described is not supported, wherever it is
                JSInvalidTypeInfo invalidTypeInfo => FailWithReason(SR.Format(SR.TypeNotSupportedName, invalidTypeInfo.FullTypeName)),
                JSNullableTypeInfo nullableTypeInfo => ResolveNullable(nullableTypeInfo, annotation),
                JSArrayTypeInfo arrayTypeInfo => ResolveArray(arrayTypeInfo, annotation),
                JSArraySegmentTypeInfo segmentTypeInfo => ResolveMemoryView(MarshalerKind.ArraySegment, segmentTypeInfo.ElementTypeInfo, segmentTypeInfo.FullTypeName, annotation),
                JSSpanTypeInfo spanTypeInfo => ResolveMemoryView(MarshalerKind.Span, spanTypeInfo.ElementTypeInfo, spanTypeInfo.FullTypeName, annotation),
                JSTaskTypeInfo taskTypeInfo => ResolveTask(taskTypeInfo, annotation),
                JSFunctionTypeInfo functionTypeInfo => ResolveFunction(functionTypeInfo, annotation),
                _ => throw new UnreachableException(),
            };
        }

        // Resolves a Nullable<T> with the rules for T: the annotation names the JS type of T, and T needs one where it would on its own.
        private static JSTypeResolution ResolveNullable(JSNullableTypeInfo nullableTypeInfo, JSTypeAnnotation annotation)
        {
            // the rules for T would say that Discard is only for void; a nullable has always been unsupported with it
            if (annotation.Type is JSTypeFlags.Discard or JSTypeFlags.DiscardNoWait)
            {
                return FailUnsupported();
            }

            // a type with type arguments is not a type that has a nullable
            if (nullableTypeInfo.ResultTypeInfo is not (JSSimpleTypeInfo or JSInvalidTypeInfo))
            {
                return FailUnsupported();
            }

            JSTypeResolution underlying = Resolve(nullableTypeInfo.ResultTypeInfo, annotation);
            if (underlying.Node is not JSSimpleNode underlyingNode)
            {
                return underlying;
            }
            return new JSNullableNode(underlyingNode, nullableTypeInfo.FullTypeName);
        }

        // Resolves an array with the rules for its element: the annotation Array<T> names the JS type of the element,
        // and the element needs one where it would on its own. Only some element types have an array.
        private static JSTypeResolution ResolveArray(JSArrayTypeInfo arrayTypeInfo, JSTypeAnnotation annotation)
        {
            JSTypeFlags elementJsType;
            if (annotation is JSArrayAnnotation arrayAnnotation)
            {
                elementJsType = arrayAnnotation.Element;
            }
            else if (annotation.Type == JSTypeFlags.Missing)
            {
                elementJsType = JSTypeFlags.Missing;
            }
            else
            {
                return FailBadAnnotation(annotation.Type);
            }

            // a symbol that cannot be described is left to the resolution of the element
            if (arrayTypeInfo.ElementTypeInfo is not (JSInvalidTypeInfo or JSSimpleTypeInfo { KnownType: KnownManagedType.Byte or KnownManagedType.String or KnownManagedType.Double or KnownManagedType.Single or KnownManagedType.Int32 or KnownManagedType.JSObject or KnownManagedType.Object }))
            {
                return FailUnsupported();
            }

            JSTypeResolution element = Resolve(arrayTypeInfo.ElementTypeInfo, new JSSimpleAnnotation(elementJsType));
            if (element.Node is not JSSimpleNode elementNode)
            {
                return element;
            }
            return new JSArrayNode(elementNode, arrayTypeInfo.FullTypeName);
        }

        // Resolves a Span or an ArraySegment. Its annotation, MemoryView, has no argument, so the element type is checked and not resolved:
        // only some element types have a view, and the view needs an annotation.
        private static JSTypeResolution ResolveMemoryView(MarshalerKind viewKind, JSTypeInfo elementTypeInfo, string managedTypeName, JSTypeAnnotation annotation)
        {
            if (annotation.Type is not (JSTypeFlags.MemoryView or JSTypeFlags.Missing))
            {
                return FailBadAnnotation(annotation.Type);
            }

            // a symbol that cannot be described is left to the resolution of the element
            if (elementTypeInfo is JSInvalidTypeInfo)
            {
                return Resolve(elementTypeInfo, annotation);
            }

            MarshalerKind? elementKind = (elementTypeInfo as JSSimpleTypeInfo)?.KnownType switch
            {
                KnownManagedType.Byte => MarshalerKind.Byte,
                KnownManagedType.Int32 => MarshalerKind.Int32,
                KnownManagedType.Double => MarshalerKind.Double,
                KnownManagedType.Single => MarshalerKind.Single,
                _ => null,
            };
            if (elementKind is not MarshalerKind element)
            {
                return FailUnsupported();
            }

            if (annotation.Type == JSTypeFlags.Missing)
            {
                return FailNeedsAnnotation();
            }
            return new JSViewNode(viewKind, new JSSimpleNode(element, elementTypeInfo.FullTypeName), managedTypeName);
        }

        // Resolves a Task with the rules for its result: the annotation Promise<T> names the JS type of the result, and the result needs one where it would on its own.
        // A Task without a result takes Promise<Void>, or no annotation.
        // A Task whose result has type arguments, an array, a nullable or a delegate, needs the annotation at every level.
        private static JSTypeResolution ResolveTask(JSTaskTypeInfo taskTypeInfo, JSTypeAnnotation annotation)
        {
            JSTypeInfo resultTypeInfo = taskTypeInfo.ResultTypeInfo;
            if (resultTypeInfo is JSTaskTypeInfo or JSSpanTypeInfo or JSArraySegmentTypeInfo)
            {
                return FailUnsupported();
            }

            JSTypeAnnotation resultAnnotation;
            if (annotation is JSPromiseAnnotation promiseAnnotation)
            {
                resultAnnotation = promiseAnnotation.Result;
            }
            else if (annotation.Type == JSTypeFlags.Missing)
            {
                resultAnnotation = annotation;
            }
            else
            {
                return FailBadAnnotation(annotation.Type);
            }

            if (resultTypeInfo.KnownType == KnownManagedType.Void)
            {
                if (resultAnnotation.Type is not (JSTypeFlags.Void or JSTypeFlags.Missing))
                {
                    return FailUnsupported();
                }
                return new JSTaskNode(null, taskTypeInfo.FullTypeName);
            }

            JSTypeResolution result = Resolve(resultTypeInfo, resultAnnotation);
            if (result.Node is not { } resultNode)
            {
                return result;
            }
            if (annotation.Type == JSTypeFlags.Missing && resultTypeInfo is not JSSimpleTypeInfo)
            {
                return FailNeedsAnnotation();
            }
            return new JSTaskNode(resultNode, taskTypeInfo.FullTypeName);
        }

        // Resolves a delegate with the rules for each of its arguments: the annotation Function<T...> names the JS type of each, and an argument needs one where it would on its own.
        // A delegate always needs the annotation, and fails with the reason of the first argument that cannot be bound.
        private static JSTypeResolution ResolveFunction(JSFunctionTypeInfo functionTypeInfo, JSTypeAnnotation annotation)
        {
            if (functionTypeInfo.ArgsTypeInfo.Array.Any(argument => argument is JSArrayTypeInfo or JSFunctionTypeInfo or JSSpanTypeInfo or JSArraySegmentTypeInfo))
            {
                return FailUnsupported();
            }

            var functionAnnotation = annotation as JSFunctionAnnotation;
            if (functionAnnotation is not null)
            {
                if (functionAnnotation.Arguments.Length != functionTypeInfo.ArgsTypeInfo.Length)
                {
                    return FailUnsupported();
                }
                if (functionTypeInfo.ArgsTypeInfo.Length > (functionTypeInfo.IsAction ? 3 : 4))
                {
                    return FailWithReason(SR.FuncTooManyArgs);
                }
            }
            else if (annotation.Type != JSTypeFlags.Missing)
            {
                return FailBadAnnotation(annotation.Type);
            }

            var arguments = new JSMarshalerTypeNode[functionTypeInfo.ArgsTypeInfo.Length];
            for (int i = 0; i < arguments.Length; i++)
            {
                // without an annotation, the arguments are resolved without one to tell what is wrong with them
                JSTypeAnnotation argumentAnnotation = functionAnnotation is null ? annotation : functionAnnotation.Arguments[i];
                JSTypeResolution argument = Resolve(functionTypeInfo.ArgsTypeInfo[i], argumentAnnotation);
                if (argument.Node is not { } argumentNode)
                {
                    return argument;
                }
                arguments[i] = argumentNode;
            }

            if (functionAnnotation is null)
            {
                return FailNeedsAnnotation();
            }
            return new JSDelegateNode(functionTypeInfo.IsAction, arguments.ToSequenceEqualImmutableArray(), functionTypeInfo.FullTypeName);
        }

        // The rules for a simple type, also for an element, a result or an argument: the JS type that the annotation names, or the default for the type
        // where it has one, and where it has not, the request to annotate it. Each row names the marshaler kind of the simple type.
        private static JSTypeResolution ResolveSimple(JSSimpleTypeInfo simpleTypeInfo, JSTypeFlags jsType)
        {
            string name = simpleTypeInfo.FullTypeName;
            return (simpleTypeInfo.KnownType, jsType) switch
            {
                // void
                (KnownManagedType.Void, JSTypeFlags.Void) => new JSSimpleNode(MarshalerKind.Void, name),
                (KnownManagedType.Void, JSTypeFlags.None or JSTypeFlags.Discard or JSTypeFlags.Missing) => new JSSimpleNode(MarshalerKind.Discard, name),
                (KnownManagedType.Void, JSTypeFlags.DiscardNoWait) => new JSSimpleNode(MarshalerKind.DiscardNoWait, name),

                // primitive, annotated or missing
                (KnownManagedType.Boolean, JSTypeFlags.Boolean or JSTypeFlags.Missing) => new JSSimpleNode(MarshalerKind.Boolean, name),
                (KnownManagedType.Byte, JSTypeFlags.Number or JSTypeFlags.Missing) => new JSSimpleNode(MarshalerKind.Byte, name),
                (KnownManagedType.Char, JSTypeFlags.String or JSTypeFlags.Missing) => new JSSimpleNode(MarshalerKind.Char, name),
                (KnownManagedType.Int16, JSTypeFlags.Number or JSTypeFlags.Missing) => new JSSimpleNode(MarshalerKind.Int16, name),
                (KnownManagedType.Int32, JSTypeFlags.Number or JSTypeFlags.Missing) => new JSSimpleNode(MarshalerKind.Int32, name),
                (KnownManagedType.Single, JSTypeFlags.Number or JSTypeFlags.Missing) => new JSSimpleNode(MarshalerKind.Single, name),
                (KnownManagedType.Double, JSTypeFlags.Number or JSTypeFlags.Missing) => new JSSimpleNode(MarshalerKind.Double, name),
                (KnownManagedType.IntPtr, JSTypeFlags.Number or JSTypeFlags.Missing) => new JSSimpleNode(MarshalerKind.IntPtr, name),
                (KnownManagedType.Exception, JSTypeFlags.Error or JSTypeFlags.Missing) => new JSSimpleNode(MarshalerKind.Exception, name),
                (KnownManagedType.JSObject, JSTypeFlags.Object or JSTypeFlags.Missing) => new JSSimpleNode(MarshalerKind.JSObject, name),
                (KnownManagedType.String, JSTypeFlags.String or JSTypeFlags.Missing) => new JSSimpleNode(MarshalerKind.String, name),

                // primitive, annotated only
                (KnownManagedType.Int64, JSTypeFlags.Number) => new JSSimpleNode(MarshalerKind.Int52, name),
                (KnownManagedType.Int64, JSTypeFlags.BigInt) => new JSSimpleNode(MarshalerKind.BigInt64, name),
                (KnownManagedType.DateTime, JSTypeFlags.Date) => new JSSimpleNode(MarshalerKind.DateTime, name),
                (KnownManagedType.DateTimeOffset, JSTypeFlags.Date) => new JSSimpleNode(MarshalerKind.DateTimeOffset, name),
                (KnownManagedType.Object, JSTypeFlags.Any) => new JSSimpleNode(MarshalerKind.Object, name),
                (KnownManagedType.Int64 or KnownManagedType.DateTime or KnownManagedType.DateTimeOffset or KnownManagedType.Object, JSTypeFlags.Missing) => FailNeedsAnnotation(),

                _ => FailBadAnnotation(jsType),
            };
        }

        // The annotation does not fit the type: Discard and DiscardNoWait are only for void, and any other annotation is unsupported for the type.
        private static JSTypeResolution FailBadAnnotation(JSTypeFlags jsType)
        {
            return jsType switch
            {
                JSTypeFlags.Discard => FailWithReason(SR.DiscardOnlyVoid),
                JSTypeFlags.DiscardNoWait => FailWithReason(SR.DiscardNoWaitOnlyVoid),
                _ => FailUnsupported(),
            };
        }

        private static JSTypeResolutionFailure FailUnsupported() => new(JSTypeResolutionFailureKind.Unsupported);

        private static JSTypeResolutionFailure FailNeedsAnnotation() => new(JSTypeResolutionFailureKind.NeedsAnnotation);

        private static JSTypeResolutionFailure FailWithReason(string reason) => new(JSTypeResolutionFailureKind.Reason, reason);
    }
}
