// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;
using Microsoft.CodeAnalysis;
using System.Collections.Generic;
using System.Diagnostics;
using System.Data;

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

            return Create(info, info.MarshallingAttributeInfo as JSMarshallingInfo, context).Generator;
        }

        public static JSBindingType GetMarshallerTypeForBinding(TypePositionInfo info, StubCodeContext context)
        {
            return Create(info, info.MarshallingAttributeInfo as JSMarshallingInfo, context).GetBindingType();
        }

        // Binding is set for a nested type; for the others, Kind and SubKinds make a binding type that is one level deep.
        private record struct ResolvedGeneratorAndType(ResolvedGenerator Generator, MarshalerKind Kind, IEnumerable<MarshalerKind>? SubKinds = null, JSBindingType? Binding = null)
        {
            public readonly JSBindingType GetBindingType() => Binding ?? new JSBindingType(Kind, SubKinds?.Select(static subKind => new JSBindingType(subKind)).ToArray());
        }

        private static ResolvedGeneratorAndType Create(TypePositionInfo info, JSMarshallingInfo jsMarshalingInfo, StubCodeContext context)
        {
            switch (jsMarshalingInfo)
            {
                // invalid
                case { TypeInfo: JSInvalidTypeInfo }:
                    return new(ResolvedGenerator.NotSupported(info, context, new(info)), MarshalerKind.None);

                // action + function
                case { TypeInfo: JSFunctionTypeInfo function }:
                    return CreateFunction(info, context, function, jsMarshalingInfo.JSType, jsMarshalingInfo.NestedJSTypeArguments?.Array ?? ImmutableArray<JSTypeArgument>.Empty);

                // task of an array or a delegate
                case { TypeInfo: JSTypeInfo nested } when IsNested(nested):
                    return CreateNested(info, context, nested, jsMarshalingInfo.JSType, jsMarshalingInfo.NestedJSTypeArguments?.Array ?? ImmutableArray<JSTypeArgument>.Empty);

                // primitive
                case { TypeInfo: JSSimpleTypeInfo simple }:
                    return Create(info, context, simple.KnownType, [], jsMarshalingInfo.JSType, new(ImmutableArray<JSTypeFlags>.Empty));

                // nullable
                case { TypeInfo: JSNullableTypeInfo nullable }:
                    return CreateNullable(info, context, nullable, jsMarshalingInfo.JSType);

                // array
                case { TypeInfo: JSArrayTypeInfo array }:
                    return CreateArray(info, context, array.ElementTypeInfo.KnownType, jsMarshalingInfo.JSType, jsMarshalingInfo.NestedJSTypeArguments?.Array ?? ImmutableArray<JSTypeArgument>.Empty);

                // array segment
                case { TypeInfo: JSArraySegmentTypeInfo segment }:
                    return CreateView(info, context, MarshalerKind.ArraySegment, segment.ElementTypeInfo.KnownType, jsMarshalingInfo.JSType);

                // span
                case { TypeInfo: JSSpanTypeInfo span }:
                    return CreateView(info, context, MarshalerKind.Span, span.ElementTypeInfo.KnownType, jsMarshalingInfo.JSType);

                // task
                case { TypeInfo: JSTaskTypeInfo task }:
                    return CreateTask(info, context, task, jsMarshalingInfo.JSType, jsMarshalingInfo.NestedJSTypeArguments?.Array ?? ImmutableArray<JSTypeArgument>.Empty);

                default:
                    return new(ResolvedGenerator.NotSupported(info, context, new(info)), MarshalerKind.None);
            }
        }

        // Resolves a Nullable<T> with the rules for T: the annotation names the JS type of T, and T needs one where it would on its own.
        // The generator for T writes the code: the ToJS and ToManaged overloads for T? have the same names as those for T.
        private static ResolvedGeneratorAndType CreateNullable(TypePositionInfo info, StubCodeContext context, JSNullableTypeInfo nullable, JSTypeFlags jsType)
        {
            // the rules for T would say that Discard is only for void; a nullable has always been unsupported with it
            if (jsType is JSTypeFlags.Discard or JSTypeFlags.DiscardNoWait)
            {
                return Fail(info, context, SR.Format(SR.TypeNotSupportedName, info.ManagedType.FullTypeName));
            }

            ResolvedGeneratorAndType underlying = Create(info, context, nullable.ResultTypeInfo.KnownType, [], jsType, new(ImmutableArray<JSTypeFlags>.Empty));
            if (!underlying.Generator.IsResolvedWithoutErrors)
            {
                return underlying;
            }
            return underlying with { Kind = MarshalerKind.Nullable, SubKinds = [underlying.Kind] };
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
                    return Fail(info, context, SR.Format(SR.TypeNotSupportedName, info.ManagedType.FullTypeName));
                }
                return new(ResolvedGenerator.Resolved(new PrimitiveJSGenerator(info, context, viewKind)), viewKind, [element]);
            }
            if (jsType == JSTypeFlags.Missing && elementKind is not null)
            {
                return Fail(info, context, SR.Format(SR.UseJSMarshalAsAttribute, info.ManagedType.FullTypeName));
            }
            return FallThrough(info, context, jsType);
        }

        // Resolves a Task whose result is a simple type, or void, with the rules for the result: the annotation Promise<T> names the JS type of the result,
        // and the result needs one where it would on its own. A Task without a result takes Promise<Void>, or no annotation.
        private static ResolvedGeneratorAndType CreateTask(TypePositionInfo info, StubCodeContext context, JSTaskTypeInfo task, JSTypeFlags jsType, ImmutableArray<JSTypeArgument> jsTypeArguments)
        {
            JSTypeFlags resultJsType;
            if (jsType == JSTypeFlags.Missing)
            {
                resultJsType = JSTypeFlags.Missing;
            }
            else if (jsType == JSTypeFlags.Promise && jsTypeArguments.Length == 1)
            {
                resultJsType = jsTypeArguments[0].Type;
            }
            else
            {
                return FallThrough(info, context, jsType);
            }

            KnownManagedType resultType = task.ResultTypeInfo.KnownType;
            if (resultType == KnownManagedType.Void)
            {
                if (resultJsType is not (JSTypeFlags.Void or JSTypeFlags.Missing))
                {
                    return Fail(info, context, SR.Format(SR.TypeNotSupportedName, info.ManagedType.FullTypeName));
                }
                return new(ResolvedGenerator.Resolved(new TaskJSGenerator(info, context, MarshalerKind.Void)), MarshalerKind.Task, []);
            }

            ResolvedGeneratorAndType result = Create(info, context, resultType, [], resultJsType, new(ImmutableArray<JSTypeFlags>.Empty));
            if (!result.Generator.IsResolvedWithoutErrors)
            {
                // an annotation that does not fit the result is unsupported; the result on its own can ask for one
                return resultJsType == JSTypeFlags.Missing ? result : Fail(info, context, SR.Format(SR.TypeNotSupportedName, info.ManagedType.FullTypeName));
            }
            return new(ResolvedGenerator.Resolved(new TaskJSGenerator(info, context, result.Kind)), MarshalerKind.Task, [result.Kind]);
        }

        // Resolves a delegate with the rules for each of its arguments: the annotation Function<T...> names the JS type of each, and an argument needs one where it would on its own.
        // A delegate with an argument that nests, a Task, needs the annotation at every level and fails with the reason of its argument.
        // A delegate whose arguments are all simple types has always bound an argument that its annotation does not fit as None, without a reason.
        private static ResolvedGeneratorAndType CreateFunction(TypePositionInfo info, StubCodeContext context, JSFunctionTypeInfo function, JSTypeFlags jsType, ImmutableArray<JSTypeArgument> jsTypeArguments)
        {
            bool nested = IsNested(function);
            if (jsType == JSTypeFlags.Missing)
            {
                return Fail(info, context, SR.Format(SR.UseJSMarshalAsAttribute, info.ManagedType.FullTypeName));
            }
            if (jsType != JSTypeFlags.Function)
            {
                return nested ? Fail(info, context, SR.Format(SR.TypeNotSupportedName, info.ManagedType.FullTypeName)) : FallThrough(info, context, jsType);
            }
            if (jsTypeArguments.Length != function.ArgsTypeInfo.Length)
            {
                return Fail(info, context, SR.Format(SR.TypeNotSupportedName, info.ManagedType.FullTypeName));
            }
            if (function.ArgsTypeInfo.Length > (function.IsAction ? 3 : 4))
            {
                return Fail(info, context, SR.FuncTooManyArgs);
            }

            var arguments = new JSBindingType[function.ArgsTypeInfo.Length];
            for (int i = 0; i < arguments.Length; i++)
            {
                ResolvedGeneratorAndType argument = nested
                    ? CreateChild(info, context, function.ArgsTypeInfo[i], jsTypeArguments[i])
                    : Create(info, context, function.ArgsTypeInfo[i].KnownType, [], jsTypeArguments[i].Type, new(ImmutableArray<JSTypeFlags>.Empty));
                if (nested && !argument.Generator.IsResolvedWithoutErrors)
                {
                    return argument;
                }
                arguments[i] = argument.GetBindingType();
            }
            MarshalerKind kind = function.IsAction ? MarshalerKind.Action : MarshalerKind.Function;
            return new(
                ResolvedGenerator.Resolved(new FuncJSGenerator(info, context, function.IsAction, Array.ConvertAll(arguments, static argument => argument.Kind), arguments)),
                kind,
                Binding: new JSBindingType(kind, arguments));
        }

        // Resolves an array with the rules for its element: the annotation Array<T> names the JS type of the element,
        // and the element needs one where it would on its own. Only some element types have an array.
        private static ResolvedGeneratorAndType CreateArray(TypePositionInfo info, StubCodeContext context, KnownManagedType elementType, JSTypeFlags jsType, ImmutableArray<JSTypeArgument> jsTypeArguments)
        {
            JSTypeFlags elementJsType;
            if (jsType == JSTypeFlags.Missing)
            {
                elementJsType = JSTypeFlags.Missing;
            }
            else if (jsType == JSTypeFlags.Array && jsTypeArguments.Length == 1)
            {
                elementJsType = jsTypeArguments[0].Type;
            }
            else
            {
                return FallThrough(info, context, jsType);
            }

            if (elementType is not (KnownManagedType.Byte or KnownManagedType.String or KnownManagedType.Double or KnownManagedType.Single or KnownManagedType.Int32 or KnownManagedType.JSObject or KnownManagedType.Object))
            {
                return Fail(info, context, SR.Format(SR.TypeNotSupportedName, info.ManagedType.FullTypeName));
            }

            ResolvedGeneratorAndType element = Create(info, context, elementType, [], elementJsType, new(ImmutableArray<JSTypeFlags>.Empty));
            if (!element.Generator.IsResolvedWithoutErrors)
            {
                // an annotation that does not fit the element is unsupported; the element on its own can ask for one
                return elementJsType == JSTypeFlags.Missing ? element : Fail(info, context, SR.Format(SR.TypeNotSupportedName, info.ManagedType.FullTypeName));
            }
            return new(ResolvedGenerator.Resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Array)), MarshalerKind.Array, [element.Kind]);
        }

        // A Task of an array or a delegate, or a delegate with a Task argument or result.
        private static bool IsNested(JSTypeInfo typeInfo) => typeInfo switch
        {
            JSTaskTypeInfo { ResultTypeInfo: not JSSimpleTypeInfo } => true,
            JSFunctionTypeInfo function => function.ArgsTypeInfo.Any(static argument => argument is not JSSimpleTypeInfo),
            _ => false,
        };

        // Resolves a nested type, at the top level or as a child. The annotation has to name the JS type at every level.
        // A child that nests again comes back here, so the nested shapes compose: Task<Func<Task<int>>> is a Task of a delegate with a Task result.
        private static ResolvedGeneratorAndType CreateNested(TypePositionInfo info, StubCodeContext context, JSTypeInfo typeInfo, JSTypeFlags jsType, ImmutableArray<JSTypeArgument> jsTypeArguments)
        {
            if (jsType == JSTypeFlags.Missing)
            {
                return Fail(info, context, SR.Format(SR.UseJSMarshalAsAttribute, info.ManagedType.FullTypeName));
            }

            switch (typeInfo)
            {
                case JSTaskTypeInfo task when jsType == JSTypeFlags.Promise && jsTypeArguments.Length == 1:
                {
                    ResolvedGeneratorAndType result = CreateChild(info, context, task.ResultTypeInfo, jsTypeArguments[0]);
                    if (result.Binding is not JSBindingType resultBinding)
                    {
                        return result;
                    }
                    return new(
                        ResolvedGenerator.Resolved(new TaskJSGenerator(info, context, resultBinding.Kind, resultBinding)),
                        MarshalerKind.Task,
                        Binding: new JSBindingType(MarshalerKind.Task, [resultBinding]));
                }
                default:
                    return Fail(info, context, SR.Format(SR.TypeNotSupportedName, info.ManagedType.FullTypeName));
            }
        }

        // Resolves a Task result or a delegate argument: a nested child with the rules above, any other with the rules for a top-level type.
        // Only its binding type is kept: the generator of the parent writes the marshalling code for its children.
        private static ResolvedGeneratorAndType CreateChild(TypePositionInfo info, StubCodeContext context, JSTypeInfo typeInfo, JSTypeArgument jsTypeArgument)
        {
            ResolvedGeneratorAndType child = typeInfo switch
            {
                JSFunctionTypeInfo function => CreateFunction(info, context, function, jsTypeArgument.Type, jsTypeArgument.Arguments.Array),
                JSTaskTypeInfo task when IsNested(task) => CreateNested(info, context, task, jsTypeArgument.Type, jsTypeArgument.Arguments.Array),
                JSTaskTypeInfo task => CreateTask(info, context, task, jsTypeArgument.Type, jsTypeArgument.Arguments.Array),
                JSArrayTypeInfo array => CreateArray(info, context, array.ElementTypeInfo.KnownType, jsTypeArgument.Type, jsTypeArgument.Arguments.Array),
                _ => Create(info, context, typeInfo.KnownType, [], jsTypeArgument.Type, jsTypeArgument.ArgumentTypes),
            };
            if (!child.Generator.IsResolvedWithoutErrors)
            {
                return child;
            }

            // the rules for a delegate let an argument that does not match its annotation through as None
            JSBindingType binding = child.GetBindingType();
            if (binding.Kind == MarshalerKind.None || binding.Arguments?.Any(static argument => argument.Kind == MarshalerKind.None) == true)
            {
                return Fail(info, context, SR.Format(SR.TypeNotSupportedName, info.ManagedType.FullTypeName));
            }
            return child with { Binding = binding };
        }

        // What the rule table says to a type and an annotation that no row for the type takes: Discard is only for void, any other is unsupported.
        private static ResolvedGeneratorAndType FallThrough(TypePositionInfo info, StubCodeContext context, JSTypeFlags jsType)
        {
            return jsType switch
            {
                JSTypeFlags.Discard => Fail(info, context, SR.DiscardOnlyVoid),
                JSTypeFlags.DiscardNoWait => Fail(info, context, SR.DiscardNoWaitOnlyVoid),
                _ => Fail(info, context, SR.Format(SR.TypeNotSupportedName, info.ManagedType.FullTypeName)),
            };
        }

        private static ResolvedGeneratorAndType Fail(TypePositionInfo info, StubCodeContext context, string failReason)
        {
            return new(
                ResolvedGenerator.NotSupported(info, context, new(info)
                {
                    NotSupportedDetails = failReason
                }),
                MarshalerKind.None);
        }

        private static ResolvedGeneratorAndType Create(TypePositionInfo info, StubCodeContext context, KnownManagedType marshaledType, KnownManagedType[] argumentTypes, JSTypeFlags jsType, SequenceEqualImmutableArray<JSTypeFlags>? jsTypeArguments)
        {
            return (marshaledType, jsType, argumentTypes, jsTypeArguments) switch
            {
                // void
                (KnownManagedType.Void, JSTypeFlags.Void, _, _) => resolved(new Forwarder().Bind(info, context), MarshalerKind.Void),
                (KnownManagedType.Void, JSTypeFlags.None or JSTypeFlags.Discard, _, _) => resolved(new Forwarder().Bind(info, context), MarshalerKind.Discard),
                (KnownManagedType.Void, JSTypeFlags.DiscardNoWait, _, _) => resolved(new Forwarder().Bind(info, context), MarshalerKind.DiscardNoWait),

                // void missing
                (KnownManagedType.Void, JSTypeFlags.Missing, _, _) => resolved(new Forwarder().Bind(info, context), MarshalerKind.Discard),

                // primitive
                (KnownManagedType.Boolean, JSTypeFlags.Boolean, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Boolean), MarshalerKind.Boolean),
                (KnownManagedType.Byte, JSTypeFlags.Number, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Byte), MarshalerKind.Byte),
                (KnownManagedType.Char, JSTypeFlags.String, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Char), MarshalerKind.Char),
                (KnownManagedType.Int16, JSTypeFlags.Number, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Int16), MarshalerKind.Int16),
                (KnownManagedType.Int32, JSTypeFlags.Number, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Int32), MarshalerKind.Int32),
                (KnownManagedType.Int64, JSTypeFlags.Number, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Int52), MarshalerKind.Int52),
                (KnownManagedType.Int64, JSTypeFlags.BigInt, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.BigInt64), MarshalerKind.BigInt64),
                (KnownManagedType.Single, JSTypeFlags.Number, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Single), MarshalerKind.Single),
                (KnownManagedType.Double, JSTypeFlags.Number, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Double), MarshalerKind.Double),
                (KnownManagedType.IntPtr, JSTypeFlags.Number, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.IntPtr), MarshalerKind.IntPtr),
                (KnownManagedType.DateTime, JSTypeFlags.Date, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.DateTime), MarshalerKind.DateTime),
                (KnownManagedType.DateTimeOffset, JSTypeFlags.Date, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.DateTimeOffset), MarshalerKind.DateTimeOffset),
                (KnownManagedType.Exception, JSTypeFlags.Error, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Exception), MarshalerKind.Exception),
                (KnownManagedType.JSObject, JSTypeFlags.Object, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.JSObject), MarshalerKind.JSObject),
                (KnownManagedType.String, JSTypeFlags.String, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.String), MarshalerKind.String),
                (KnownManagedType.Object, JSTypeFlags.Any, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Object), MarshalerKind.Object),

                // primitive missing
                (KnownManagedType.Boolean, JSTypeFlags.Missing, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Boolean), MarshalerKind.Boolean),
                (KnownManagedType.Byte, JSTypeFlags.Missing, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Byte), MarshalerKind.Byte),
                (KnownManagedType.Char, JSTypeFlags.Missing, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Char), MarshalerKind.Char),
                (KnownManagedType.Int16, JSTypeFlags.Missing, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Int16), MarshalerKind.Int16),
                (KnownManagedType.Int32, JSTypeFlags.Missing, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Int32), MarshalerKind.Int32),
                (KnownManagedType.Single, JSTypeFlags.Missing, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Single), MarshalerKind.Single),
                (KnownManagedType.Double, JSTypeFlags.Missing, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Double), MarshalerKind.Double),
                (KnownManagedType.IntPtr, JSTypeFlags.Missing, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.IntPtr), MarshalerKind.IntPtr),
                (KnownManagedType.Exception, JSTypeFlags.Missing, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.Exception), MarshalerKind.Exception),
                (KnownManagedType.JSObject, JSTypeFlags.Missing, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.JSObject), MarshalerKind.JSObject),
                (KnownManagedType.String, JSTypeFlags.Missing, _, _) => resolved(new PrimitiveJSGenerator(info, context, MarshalerKind.String), MarshalerKind.String),

                // primitive forced
                (KnownManagedType.Int64, JSTypeFlags.Missing, _, _) => failWithReason(SR.Format(SR.UseJSMarshalAsAttribute, info.ManagedType.FullTypeName)),
                (KnownManagedType.DateTime, JSTypeFlags.Missing, _, _) => failWithReason(SR.Format(SR.UseJSMarshalAsAttribute, info.ManagedType.FullTypeName)),
                (KnownManagedType.DateTimeOffset, JSTypeFlags.Missing, _, _) => failWithReason(SR.Format(SR.UseJSMarshalAsAttribute, info.ManagedType.FullTypeName)),
                (KnownManagedType.Object, JSTypeFlags.Missing, _, _) => failWithReason(SR.Format(SR.UseJSMarshalAsAttribute, info.ManagedType.FullTypeName)),

                // void only JSType on non-void
                (not KnownManagedType.Void, JSTypeFlags.Discard, _, _) => failWithReason(SR.DiscardOnlyVoid),
                (not KnownManagedType.Void, JSTypeFlags.DiscardNoWait, _, _) => failWithReason(SR.DiscardNoWaitOnlyVoid),


                _ => failWithReason(SR.Format(SR.TypeNotSupportedName, info.ManagedType.FullTypeName)),
            };

            ResolvedGeneratorAndType failWithReason(string failReason)
            {
                return new(
                    ResolvedGenerator.NotSupported(info, context, new(info)
                    {
                        NotSupportedDetails = failReason
                    }),
                    MarshalerKind.None);
            }

            ResolvedGeneratorAndType resolved(IBoundMarshallingGenerator generator, MarshalerKind baseKind, IEnumerable<MarshalerKind>? subKinds = null)
            {
                return new(ResolvedGenerator.Resolved(generator), baseKind, subKinds);
            }
        }
    }
}
