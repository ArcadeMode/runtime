// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Immutable;
using System.Runtime.InteropServices.JavaScript;

namespace Microsoft.Interop.JavaScript
{
    // A type in the signature of a JS interop method as it is marshaled: what the C# type and its JSMarshalAs annotation resolve to, one record per shape.
    // JSTypeResolver is the only code that builds one, and only for a type that the generator marshals, so whoever reads a node can rely on its shape:
    // the generators, the marshalling lambdas and the signature that is passed to the runtime. There is no node for a type that cannot be marshaled.
    internal abstract record JSMarshalerTypeNode
    {
        private protected JSMarshalerTypeNode(MarshalerKind kind, string managedTypeName)
        {
            Kind = kind;
            ManagedTypeName = managedTypeName;
        }

        // The marshaler type that the signature names for this type.
        public MarshalerKind Kind { get; }

        // The C# type, as the marshalling lambda of a Task or a delegate declares it.
        public string ManagedTypeName { get; }

        // The marshaler types of the element, the result or the arguments, in the order that the JSMarshalerType factory takes them.
        public abstract ImmutableArray<JSMarshalerTypeNode> Children { get; }
    }

    // A type without type arguments, also the element of an array, a view or a nullable: void, discard and the types that have a ToJS and ToManaged overload of their own.
    internal sealed record JSSimpleNode(MarshalerKind Kind, string ManagedTypeName) : JSMarshalerTypeNode(Kind, ManagedTypeName)
    {
        public override ImmutableArray<JSMarshalerTypeNode> Children => [];
    }

    // The generator of the underlying type writes the code: the ToJS and ToManaged overloads for T? have the same names as those for T.
    internal sealed record JSNullableNode(JSSimpleNode Underlying, string ManagedTypeName) : JSMarshalerTypeNode(MarshalerKind.Nullable, ManagedTypeName)
    {
        public override ImmutableArray<JSMarshalerTypeNode> Children => [Underlying];
    }

    internal sealed record JSArrayNode(JSSimpleNode Element, string ManagedTypeName) : JSMarshalerTypeNode(MarshalerKind.Array, ManagedTypeName)
    {
        public override ImmutableArray<JSMarshalerTypeNode> Children => [Element];
    }

    // A Span or an ArraySegment.
    internal sealed record JSViewNode(MarshalerKind ViewKind, JSSimpleNode Element, string ManagedTypeName) : JSMarshalerTypeNode(ViewKind, ManagedTypeName)
    {
        public override ImmutableArray<JSMarshalerTypeNode> Children => [Element];
    }

    // The result is null for a Task that has none.
    internal sealed record JSTaskNode(JSMarshalerTypeNode? Result, string ManagedTypeName) : JSMarshalerTypeNode(MarshalerKind.Task, ManagedTypeName)
    {
        public override ImmutableArray<JSMarshalerTypeNode> Children => Result is null ? [] : [Result];
    }

    // The arguments of a delegate, and for a Func the result as the last one.
    internal sealed record JSDelegateNode(bool IsAction, SequenceEqualImmutableArray<JSMarshalerTypeNode> Arguments, string ManagedTypeName)
        : JSMarshalerTypeNode(IsAction ? MarshalerKind.Action : MarshalerKind.Function, ManagedTypeName)
    {
        public override ImmutableArray<JSMarshalerTypeNode> Children => Arguments.Array;
    }

    internal enum JSTypeFailureKind
    {
        // The type is not supported, and no reason is given.
        NoReason,
        // The type of the parameter is not supported, or an annotation does not fit it.
        Unsupported,
        // The type needs a JSMarshalAs annotation.
        NeedsAnnotation,
        // A reason of its own.
        Reason,
    }

    // Why a type could not be resolved. The message names the type of the parameter, which the resolver does not know, so it is written where the parameter is known.
    internal readonly record struct JSTypeFailure(JSTypeFailureKind Kind, string? Reason = null);

    // A node, or the failure that says why there is none.
    internal readonly record struct JSTypeResolution
    {
        private JSTypeResolution(JSMarshalerTypeNode? node, JSTypeFailure failure)
        {
            Node = node;
            Failure = failure;
        }

        public JSMarshalerTypeNode? Node { get; }

        public JSTypeFailure Failure { get; }

        public static implicit operator JSTypeResolution(JSMarshalerTypeNode node) => new(node, default);

        public static implicit operator JSTypeResolution(JSTypeFailure failure) => new(null, failure);
    }
}