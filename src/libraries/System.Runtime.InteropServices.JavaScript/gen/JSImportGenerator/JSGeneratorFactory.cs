// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;

namespace Microsoft.Interop.JavaScript
{
    internal sealed class JSGeneratorResolver : IMarshallingGeneratorResolver
    {
        public ResolvedGenerator Create(TypePositionInfo info, StubCodeContext context)
        {
            Debug.Assert(context != null);
            if (!info.IsErrorHandlingPosition && !info.IsManagedReturnPosition && (info.IsByRef || info.ByValueContentsMarshalKind != ByValueContentsMarshalKind.Default))
            {
                // out of scope for Net7.0
                return ResolvedGenerator.NotSupported(info, context, new(info)
                {
                    NotSupportedDetails = SR.InOutRefNotSupported
                });
            }

            if (MarshallerHelpers.GetMarshalDirection(info, context) != MarshalDirection.UnmanagedToManaged && info.ManagedIndex == TypePositionInfo.UnsetIndex)
            {
                // Use the InitOnlyJSGenerator for native-only parameters.
                return ResolvedGenerator.Resolved(new ImplicitArgumentGenerator(info, context));
            }

            return Resolve(info, info.MarshallingAttributeInfo as JSMarshallingInfo, context).Generator;
        }

        public static JSBindingType GetMarshallerTypeForBinding(TypePositionInfo info, StubCodeContext context)
        {
            return Resolve(info, info.MarshallingAttributeInfo as JSMarshallingInfo, context).Binding;
        }

        // The generator that marshals a type, and the binding type that describes the type in the signature:
        // its kind and, for a nullable, an array, a view, a Task or a delegate, the binding types of its element, result or arguments.
        private readonly record struct ResolvedGeneratorAndType(ResolvedGenerator Generator, JSBindingType Binding)
        {
            public bool IsResolved => Generator.IsResolvedWithoutErrors;
        }

        // Resolves the type of a parameter or a return value. A type that the generator cannot describe is reported without a reason.
        private static ResolvedGeneratorAndType Resolve(TypePositionInfo info, JSMarshallingInfo? jsMarshalingInfo, StubCodeContext context)
        {
            if (jsMarshalingInfo is null or { TypeInfo: JSInvalidTypeInfo })
            {
                return Fail(info, context, null);
            }

            var annotation = new JSTypeArgument(jsMarshalingInfo.JSType, jsMarshalingInfo.JSTypeArguments ?? new(ImmutableArray<JSTypeArgument>.Empty));
            return Resolve(info, context, jsMarshalingInfo.TypeInfo, annotation);
        }

        // Resolves a type with its annotation, which is a tree: the JS type, and the annotations of the element, the result or the arguments.
        // A type with children resolves each of them the same way, and checks the result.
        private static ResolvedGeneratorAndType Resolve(TypePositionInfo info, StubCodeContext context, JSTypeInfo typeInfo, JSTypeArgument annotation)
        {
            return typeInfo switch
            {
                JSSimpleTypeInfo simple => ResolveLeaf(info, context, simple.KnownType, annotation.Type),
                JSNullableTypeInfo nullable => CreateNullable(info, context, nullable, annotation.Type),
                JSArrayTypeInfo array => CreateArray(info, context, array.ElementTypeInfo.KnownType, annotation),
                JSArraySegmentTypeInfo segment => CreateView(info, context, MarshalerKind.ArraySegment, segment.ElementTypeInfo.KnownType, annotation.Type),
                JSSpanTypeInfo span => CreateView(info, context, MarshalerKind.Span, span.ElementTypeInfo.KnownType, annotation.Type),
                JSTaskTypeInfo task => CreateTask(info, context, task, annotation),
                JSFunctionTypeInfo function => CreateFunction(info, context, function, annotation),
                _ => Fail(info, context, null),
            };
        }

        // Resolves the result of a Task or an argument of a delegate that nests. A child that is a delegate with simple arguments has bound an argument
        // that its annotation does not fit as None; a child is unsupported then.
        private static ResolvedGeneratorAndType ResolveChild(TypePositionInfo info, StubCodeContext context, JSTypeInfo typeInfo, JSTypeArgument annotation)
        {
            ResolvedGeneratorAndType child = Resolve(info, context, typeInfo, annotation);
            if (child.IsResolved && (child.Binding.Kind == MarshalerKind.None || child.Binding.Arguments?.Any(static argument => argument.Kind == MarshalerKind.None) == true))
            {
                return Unsupported(info, context);
            }
            return child;
        }

        // A Task of an array, a delegate or a nullable, or a delegate with a Task or nullable argument: the annotation has to name the JS type at every level.
        private static bool IsNested(JSTypeInfo typeInfo) => typeInfo switch
        {
            JSTaskTypeInfo { ResultTypeInfo: not JSSimpleTypeInfo } => true,
            JSFunctionTypeInfo function => function.ArgsTypeInfo.Any(static argument => argument is not JSSimpleTypeInfo),
            _ => false,
        };

        // Resolves a Nullable<T> with the rules for T: the annotation names the JS type of T, and T needs one where it would on its own.
        // The generator for T writes the code: the ToJS and ToManaged overloads for T? have the same names as those for T.
        private static ResolvedGeneratorAndType CreateNullable(TypePositionInfo info, StubCodeContext context, JSNullableTypeInfo nullable, JSTypeFlags jsType)
        {
            // the rules for T would say that Discard is only for void; a nullable has always been unsupported with it
            if (jsType is JSTypeFlags.Discard or JSTypeFlags.DiscardNoWait)
            {
                return Unsupported(info, context);
            }

            ResolvedGeneratorAndType underlying = ResolveLeaf(info, context, nullable.ResultTypeInfo.KnownType, jsType);
            if (!underlying.IsResolved)
            {
                return underlying;
            }
            return new(underlying.Generator, new JSBindingType(MarshalerKind.Nullable, [underlying.Binding]));
        }

        // Resolves an array with the rules for its element: the annotation Array<T> names the JS type of the element,
        // and the element needs one where it would on its own. Only some element types have an array.
        private static ResolvedGeneratorAndType CreateArray(TypePositionInfo info, StubCodeContext context, KnownManagedType elementType, JSTypeArgument annotation)
        {
            JSTypeFlags elementJsType;
            if (annotation.Type == JSTypeFlags.Missing)
            {
                elementJsType = JSTypeFlags.Missing;
            }
            else if (annotation.Type == JSTypeFlags.Array && annotation.Arguments.Length == 1)
            {
                elementJsType = annotation.Arguments[0].Type;
            }
            else
            {
                return FallThrough(info, context, annotation.Type);
            }

            if (elementType is not (KnownManagedType.Byte or KnownManagedType.String or KnownManagedType.Double or KnownManagedType.Single or KnownManagedType.Int32 or KnownManagedType.JSObject or KnownManagedType.Object))
            {
                return Unsupported(info, context);
            }

            ResolvedGeneratorAndType element = ResolveLeaf(info, context, elementType, elementJsType);
            if (!element.IsResolved)
            {
                // an annotation that does not fit the element is unsupported; the element on its own can ask for one
                return elementJsType == JSTypeFlags.Missing ? element : Unsupported(info, context);
            }
            return Resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Array), new JSBindingType(MarshalerKind.Array, [element.Binding]));
        }

        // Resolves a Span or an ArraySegment. Its annotation, MemoryView, has no argument, so the element type is checked and not resolved:
        // only some element types have a view, and the view needs an annotation.
        private static ResolvedGeneratorAndType CreateView(TypePositionInfo info, StubCodeContext context, MarshalerKind viewKind, KnownManagedType elementType, JSTypeFlags jsType)
        {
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
                    return Unsupported(info, context);
                }
                return Resolved(new PrimitiveJSGenerator(info, context, viewKind), new JSBindingType(viewKind, [new JSBindingType(element)]));
            }
            if (jsType == JSTypeFlags.Missing && elementKind is not null)
            {
                return NeedsAnnotation(info, context);
            }
            return FallThrough(info, context, jsType);
        }

        // Resolves a Task with the rules for its result: the annotation Promise<T> names the JS type of the result, and the result needs one where it would on its own.
        // A Task without a result takes Promise<Void>, or no annotation.
        // A Task whose result nests, an array or a delegate, needs the annotation at every level and fails with the reason of its result.
        private static ResolvedGeneratorAndType CreateTask(TypePositionInfo info, StubCodeContext context, JSTaskTypeInfo task, JSTypeArgument annotation)
        {
            bool nested = IsNested(task);
            JSTypeArgument resultAnnotation;
            if (annotation.Type == JSTypeFlags.Promise && annotation.Arguments.Length == 1)
            {
                resultAnnotation = annotation.Arguments[0];
            }
            else if (annotation.Type == JSTypeFlags.Missing)
            {
                if (nested)
                {
                    return NeedsAnnotation(info, context);
                }
                resultAnnotation = new JSTypeArgument(JSTypeFlags.Missing, new(ImmutableArray<JSTypeArgument>.Empty));
            }
            else
            {
                return nested ? Unsupported(info, context) : FallThrough(info, context, annotation.Type);
            }

            if (task.ResultTypeInfo.KnownType == KnownManagedType.Void)
            {
                if (resultAnnotation.Type is not (JSTypeFlags.Void or JSTypeFlags.Missing))
                {
                    return Unsupported(info, context);
                }
                return Resolved(new TaskJSGenerator(info, context, new JSBindingType(MarshalerKind.Void)), new JSBindingType(MarshalerKind.Task, []));
            }

            ResolvedGeneratorAndType result = ResolveChild(info, context, task.ResultTypeInfo, resultAnnotation);
            if (!result.IsResolved)
            {
                // an annotation that does not fit a simple result is unsupported; the result on its own can ask for one
                return nested || resultAnnotation.Type == JSTypeFlags.Missing ? result : Unsupported(info, context);
            }
            return Resolved(new TaskJSGenerator(info, context, result.Binding), new JSBindingType(MarshalerKind.Task, [result.Binding]));
        }

        // Resolves a delegate with the rules for each of its arguments: the annotation Function<T...> names the JS type of each, and an argument needs one where it would on its own.
        // A delegate with an argument that nests, a Task, needs the annotation at every level and fails with the reason of its argument.
        // A delegate whose arguments are all simple types has always bound an argument that its annotation does not fit as None, without a reason.
        private static ResolvedGeneratorAndType CreateFunction(TypePositionInfo info, StubCodeContext context, JSFunctionTypeInfo function, JSTypeArgument annotation)
        {
            bool nested = IsNested(function);
            if (annotation.Type == JSTypeFlags.Missing)
            {
                return NeedsAnnotation(info, context);
            }
            if (annotation.Type != JSTypeFlags.Function)
            {
                return nested ? Unsupported(info, context) : FallThrough(info, context, annotation.Type);
            }
            if (annotation.Arguments.Length != function.ArgsTypeInfo.Length)
            {
                return Unsupported(info, context);
            }
            if (function.ArgsTypeInfo.Length > (function.IsAction ? 3 : 4))
            {
                return Fail(info, context, SR.FuncTooManyArgs);
            }

            var arguments = new JSBindingType[function.ArgsTypeInfo.Length];
            for (int i = 0; i < arguments.Length; i++)
            {
                ResolvedGeneratorAndType argument = nested
                    ? ResolveChild(info, context, function.ArgsTypeInfo[i], annotation.Arguments[i])
                    : ResolveLeaf(info, context, function.ArgsTypeInfo[i].KnownType, annotation.Arguments[i].Type);
                if (nested && !argument.IsResolved)
                {
                    return argument;
                }
                arguments[i] = argument.Binding;
            }
            return Resolved(new FuncJSGenerator(info, context, function.IsAction, arguments), new JSBindingType(function.IsAction ? MarshalerKind.Action : MarshalerKind.Function, arguments));
        }

        // The rules for a type that has no children, and for an element, a result or an argument: the JS type that the annotation names, or the default for the type
        // where it has one, and where it has not, the request to annotate it.
        private static ResolvedGeneratorAndType ResolveLeaf(TypePositionInfo info, StubCodeContext context, KnownManagedType type, JSTypeFlags jsType)
        {
            return (type, jsType) switch
            {
                // void
                (KnownManagedType.Void, JSTypeFlags.Void) => Forward(info, context, MarshalerKind.Void),
                (KnownManagedType.Void, JSTypeFlags.None or JSTypeFlags.Discard or JSTypeFlags.Missing) => Forward(info, context, MarshalerKind.Discard),
                (KnownManagedType.Void, JSTypeFlags.DiscardNoWait) => Forward(info, context, MarshalerKind.DiscardNoWait),

                // primitive, annotated or missing
                (KnownManagedType.Boolean, JSTypeFlags.Boolean or JSTypeFlags.Missing) => Primitive(info, context, MarshalerKind.Boolean),
                (KnownManagedType.Byte, JSTypeFlags.Number or JSTypeFlags.Missing) => Primitive(info, context, MarshalerKind.Byte),
                (KnownManagedType.Char, JSTypeFlags.String or JSTypeFlags.Missing) => Primitive(info, context, MarshalerKind.Char),
                (KnownManagedType.Int16, JSTypeFlags.Number or JSTypeFlags.Missing) => Primitive(info, context, MarshalerKind.Int16),
                (KnownManagedType.Int32, JSTypeFlags.Number or JSTypeFlags.Missing) => Primitive(info, context, MarshalerKind.Int32),
                (KnownManagedType.Single, JSTypeFlags.Number or JSTypeFlags.Missing) => Primitive(info, context, MarshalerKind.Single),
                (KnownManagedType.Double, JSTypeFlags.Number or JSTypeFlags.Missing) => Primitive(info, context, MarshalerKind.Double),
                (KnownManagedType.IntPtr, JSTypeFlags.Number or JSTypeFlags.Missing) => Primitive(info, context, MarshalerKind.IntPtr),
                (KnownManagedType.Exception, JSTypeFlags.Error or JSTypeFlags.Missing) => Primitive(info, context, MarshalerKind.Exception),
                (KnownManagedType.JSObject, JSTypeFlags.Object or JSTypeFlags.Missing) => Primitive(info, context, MarshalerKind.JSObject),
                (KnownManagedType.String, JSTypeFlags.String or JSTypeFlags.Missing) => Primitive(info, context, MarshalerKind.String),

                // primitive, annotated only
                (KnownManagedType.Int64, JSTypeFlags.Number) => Primitive(info, context, MarshalerKind.Int52),
                (KnownManagedType.Int64, JSTypeFlags.BigInt) => Primitive(info, context, MarshalerKind.BigInt64),
                (KnownManagedType.DateTime, JSTypeFlags.Date) => Primitive(info, context, MarshalerKind.DateTime),
                (KnownManagedType.DateTimeOffset, JSTypeFlags.Date) => Primitive(info, context, MarshalerKind.DateTimeOffset),
                (KnownManagedType.Object, JSTypeFlags.Any) => Primitive(info, context, MarshalerKind.Object),
                (KnownManagedType.Int64 or KnownManagedType.DateTime or KnownManagedType.DateTimeOffset or KnownManagedType.Object, JSTypeFlags.Missing) => NeedsAnnotation(info, context),

                // void only JSType on non-void
                (not KnownManagedType.Void, JSTypeFlags.Discard) => Fail(info, context, SR.DiscardOnlyVoid),
                (not KnownManagedType.Void, JSTypeFlags.DiscardNoWait) => Fail(info, context, SR.DiscardNoWaitOnlyVoid),

                _ => Unsupported(info, context),
            };
        }

        // What a type with children is told when no rule for the type takes the annotation: Discard is only for void, any other annotation is unsupported.
        private static ResolvedGeneratorAndType FallThrough(TypePositionInfo info, StubCodeContext context, JSTypeFlags jsType)
        {
            return jsType switch
            {
                JSTypeFlags.Discard => Fail(info, context, SR.DiscardOnlyVoid),
                JSTypeFlags.DiscardNoWait => Fail(info, context, SR.DiscardNoWaitOnlyVoid),
                _ => Unsupported(info, context),
            };
        }

        private static ResolvedGeneratorAndType Resolved(IBoundMarshallingGenerator generator, JSBindingType binding)
        {
            return new(ResolvedGenerator.Resolved(generator), binding);
        }

        private static ResolvedGeneratorAndType Primitive(TypePositionInfo info, StubCodeContext context, MarshalerKind kind)
        {
            return Resolved(new PrimitiveJSGenerator(info, context, kind), new JSBindingType(kind));
        }

        private static ResolvedGeneratorAndType Forward(TypePositionInfo info, StubCodeContext context, MarshalerKind kind)
        {
            return Resolved(new Forwarder().Bind(info, context), new JSBindingType(kind));
        }

        private static ResolvedGeneratorAndType Unsupported(TypePositionInfo info, StubCodeContext context)
        {
            return Fail(info, context, SR.Format(SR.TypeNotSupportedName, info.ManagedType.FullTypeName));
        }

        private static ResolvedGeneratorAndType NeedsAnnotation(TypePositionInfo info, StubCodeContext context)
        {
            return Fail(info, context, SR.Format(SR.UseJSMarshalAsAttribute, info.ManagedType.FullTypeName));
        }

        private static ResolvedGeneratorAndType Fail(TypePositionInfo info, StubCodeContext context, string? failReason)
        {
            return new(
                ResolvedGenerator.NotSupported(info, context, new(info)
                {
                    NotSupportedDetails = failReason
                }),
                new JSBindingType(MarshalerKind.None));
        }
    }
}
