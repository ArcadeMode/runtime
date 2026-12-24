// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;

namespace Microsoft.Interop.JavaScript
{
    // Resolves the type of a parameter or a return value and its JSMarshalAs annotation to the node that describes how it is marshaled, or to the reason that it cannot be.
    // It knows nothing about the parameter or the generators: a node is only built for a type that the generator marshals, so whoever reads one can rely on it.
    // The annotation is a tree like the type: the JS type, and the annotations of the element, the result or the arguments. A type with children resolves each of them the same way.
    internal static class JSTypeResolver
    {
        // A type that the generator does not marshal is reported without a reason.
        public static JSTypeResolution Resolve(JSTypeInfo typeInfo, JSTypeAnnotation annotation)
        {
            if (!IsDescribed(typeInfo))
            {
                return new JSTypeFailure(JSTypeFailureKind.NoReason);
            }

            return ResolveType(typeInfo, annotation);
        }

        // Whether the generator marshals the shape of the type, from the leaves up. A child whose shape is not marshaled is not described, and its parent takes it as a type without type arguments:
        //   - the element of a nullable, an array, a Span or an ArraySegment has no type arguments,
        //   - the result of a Task has none, or is an array, a delegate or a nullable,
        //   - an argument of a delegate has none, or is a Task or a nullable.
        // The annotation decides what is reported for a type that is not described.
        public static bool IsDescribed(JSTypeInfo typeInfo)
        {
            return typeInfo switch
            {
                JSSimpleTypeInfo => true,
                JSInvalidTypeInfo => false,
                JSNullableTypeInfo nullable => HasNoTypeArguments(nullable.ResultTypeInfo),
                JSArrayTypeInfo array => HasNoTypeArguments(array.ElementTypeInfo),
                JSSpanTypeInfo span => HasNoTypeArguments(span.ElementTypeInfo),
                JSArraySegmentTypeInfo segment => HasNoTypeArguments(segment.ElementTypeInfo),
                JSTaskTypeInfo task => !IsDescribed(task.ResultTypeInfo) || task.ResultTypeInfo is JSSimpleTypeInfo or JSArrayTypeInfo or JSFunctionTypeInfo or JSNullableTypeInfo,
                JSFunctionTypeInfo function => function.ArgsTypeInfo.All(static argument => !IsDescribed(argument) || argument is JSSimpleTypeInfo or JSTaskTypeInfo or JSNullableTypeInfo),
                _ => throw new UnreachableException(),
            };
        }

        // A type without type arguments, or one that is not described and is taken as such.
        private static bool HasNoTypeArguments(JSTypeInfo typeInfo) => typeInfo is JSSimpleTypeInfo || !IsDescribed(typeInfo);

        private static JSTypeResolution ResolveType(JSTypeInfo typeInfo, JSTypeAnnotation annotation)
        {
            // a type that is not described has no JS type that an annotation could fit
            if (!IsDescribed(typeInfo))
            {
                return FailBadAnnotation(annotation.Type);
            }

            return typeInfo switch
            {
                JSSimpleTypeInfo simpleTypeInfo => ResolveSimple(simpleTypeInfo, annotation.Type),
                JSNullableTypeInfo nullableTypeInfo => ResolveNullable(nullableTypeInfo, annotation.Type),
                JSArrayTypeInfo arrayTypeInfo => ResolveArray(arrayTypeInfo, annotation),
                JSArraySegmentTypeInfo segmentTypeInfo => ResolveView(MarshalerKind.ArraySegment, segmentTypeInfo.ElementTypeInfo, segmentTypeInfo.FullTypeName, annotation.Type),
                JSSpanTypeInfo spanTypeInfo => ResolveView(MarshalerKind.Span, spanTypeInfo.ElementTypeInfo, spanTypeInfo.FullTypeName, annotation.Type),
                JSTaskTypeInfo taskTypeInfo => ResolveTask(taskTypeInfo, annotation),
                JSFunctionTypeInfo functionTypeInfo => ResolveFunction(functionTypeInfo, annotation),
                _ => throw new UnreachableException(),
            };
        }

        // A Task of an array, a delegate or a nullable, or a delegate with a Task or nullable argument: the annotation has to name the JS type at every level.
        private static bool IsNested(JSTaskTypeInfo taskTypeInfo) => !HasNoTypeArguments(taskTypeInfo.ResultTypeInfo);

        private static bool IsNested(JSFunctionTypeInfo functionTypeInfo) => functionTypeInfo.ArgsTypeInfo.Any(static argument => !HasNoTypeArguments(argument));

        // Resolves a Nullable<T> with the rules for T: the annotation names the JS type of T, and T needs one where it would on its own.
        private static JSTypeResolution ResolveNullable(JSNullableTypeInfo nullableTypeInfo, JSTypeFlags jsType)
        {
            // the rules for T would say that Discard is only for void; a nullable has always been unsupported with it
            if (jsType is JSTypeFlags.Discard or JSTypeFlags.DiscardNoWait)
            {
                return FailUnsupported();
            }

            if (nullableTypeInfo.ResultTypeInfo is not JSSimpleTypeInfo simpleTypeInfo)
            {
                return FailUnsupported();
            }

            JSTypeResolution underlying = ResolveSimple(simpleTypeInfo, jsType);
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

            if (arrayTypeInfo.ElementTypeInfo is not JSSimpleTypeInfo simpleTypeInfo || simpleTypeInfo.KnownType is not (KnownManagedType.Byte or KnownManagedType.String or KnownManagedType.Double or KnownManagedType.Single or KnownManagedType.Int32 or KnownManagedType.JSObject or KnownManagedType.Object))
            {
                return FailUnsupported();
            }

            JSTypeResolution element = ResolveSimple(simpleTypeInfo, elementJsType);
            if (element.Node is not JSSimpleNode elementSimple)
            {
                // an annotation that does not fit the element is unsupported; the element on its own can ask for one
                return elementJsType == JSTypeFlags.Missing ? element : FailUnsupported();
            }
            return new JSArrayNode(elementSimple, arrayTypeInfo.FullTypeName);
        }

        // Resolves a Span or an ArraySegment. Its annotation, MemoryView, has no argument, so the element type is checked and not resolved:
        // only some element types have a view, and the view needs an annotation.
        private static JSTypeResolution ResolveView(MarshalerKind viewKind, JSTypeInfo elementTypeInfo, string managedTypeName, JSTypeFlags jsType)
        {
            KnownManagedType? elementType = (elementTypeInfo as JSSimpleTypeInfo)?.KnownType;
            MarshalerKind? elementKind = elementType switch
            {
                KnownManagedType.Byte => MarshalerKind.Byte,
                KnownManagedType.Int32 => MarshalerKind.Int32,
                KnownManagedType.Double => MarshalerKind.Double,
                KnownManagedType.Single => MarshalerKind.Single,
                _ => null,
            };

            if (jsType == JSTypeFlags.MemoryView)
            {
                if (elementKind is not MarshalerKind element)
                {
                    return FailUnsupported();
                }
                return new JSViewNode(viewKind, new JSSimpleNode(element, elementTypeInfo.FullTypeName), managedTypeName);
            }
            if (jsType == JSTypeFlags.Missing && elementKind is not null)
            {
                return FailNeedsAnnotation();
            }
            return FailBadAnnotation(jsType);
        }

        // Resolves a Task with the rules for its result: the annotation Promise<T> names the JS type of the result, and the result needs one where it would on its own.
        // A Task without a result takes Promise<Void>, or no annotation.
        // A Task whose result nests, an array or a delegate, needs the annotation at every level and fails with the reason of its result.
        private static JSTypeResolution ResolveTask(JSTaskTypeInfo taskTypeInfo, JSTypeAnnotation annotation)
        {
            bool nested = IsNested(taskTypeInfo);
            JSTypeAnnotation resultAnnotation;
            if (annotation is JSPromiseAnnotation promiseAnnotation)
            {
                resultAnnotation = promiseAnnotation.Result;
            }
            else if (annotation.Type == JSTypeFlags.Missing)
            {
                if (nested)
                {
                    return FailNeedsAnnotation();
                }
                resultAnnotation = new JSSimpleAnnotation(JSTypeFlags.Missing);
            }
            else
            {
                return nested ? FailUnsupported() : FailBadAnnotation(annotation.Type);
            }

            if (taskTypeInfo.ResultTypeInfo.KnownType == KnownManagedType.Void)
            {
                if (resultAnnotation.Type is not (JSTypeFlags.Void or JSTypeFlags.Missing))
                {
                    return FailUnsupported();
                }
                return new JSTaskNode(null, taskTypeInfo.FullTypeName);
            }

            JSTypeResolution result = ResolveType(taskTypeInfo.ResultTypeInfo, resultAnnotation);
            if (result.Node is not { } resultNode)
            {
                // an annotation that does not fit a simple result is unsupported; the result on its own can ask for one
                return nested || resultAnnotation.Type == JSTypeFlags.Missing ? result : FailUnsupported();
            }
            return new JSTaskNode(resultNode, taskTypeInfo.FullTypeName);
        }

        // Resolves a delegate with the rules for each of its arguments: the annotation Function<T...> names the JS type of each, and an argument needs one where it would on its own.
        // An argument that cannot be bound fails the delegate with the reason of that argument. A delegate with an argument that nests, a Task, also needs the annotation at every level.
        private static JSTypeResolution ResolveFunction(JSFunctionTypeInfo functionTypeInfo, JSTypeAnnotation annotation)
        {
            bool nested = IsNested(functionTypeInfo);
            if (annotation.Type == JSTypeFlags.Missing)
            {
                return FailNeedsAnnotation();
            }
            if (annotation is not JSFunctionAnnotation functionAnnotation)
            {
                return nested ? FailUnsupported() : FailBadAnnotation(annotation.Type);
            }
            if (functionAnnotation.Arguments.Length != functionTypeInfo.ArgsTypeInfo.Length)
            {
                return FailUnsupported();
            }
            if (functionTypeInfo.ArgsTypeInfo.Length > (functionTypeInfo.IsAction ? 3 : 4))
            {
                return FailWithReason(SR.FuncTooManyArgs);
            }

            var arguments = new JSMarshalerTypeNode[functionTypeInfo.ArgsTypeInfo.Length];
            for (int i = 0; i < arguments.Length; i++)
            {
                JSTypeResolution argument = ResolveType(functionTypeInfo.ArgsTypeInfo[i], functionAnnotation.Arguments[i]);
                if (argument.Node is not { } argumentNode)
                {
                    return argument;
                }
                arguments[i] = argumentNode;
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
        private static JSTypeFailure FailUnsupported() => new(JSTypeFailureKind.Unsupported);

        private static JSTypeFailure FailNeedsAnnotation() => new(JSTypeFailureKind.NeedsAnnotation);

        private static JSTypeFailure FailWithReason(string reason) => new(JSTypeFailureKind.Reason, reason);
    }
}