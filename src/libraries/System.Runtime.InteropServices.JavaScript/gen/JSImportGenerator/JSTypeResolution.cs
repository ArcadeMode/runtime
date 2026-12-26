// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace Microsoft.Interop.JavaScript
{
    internal enum JSTypeResolutionFailureKind
    {
        // The type of the parameter is not supported, or an annotation does not fit it.
        Unsupported,
        // The type needs a JSMarshalAs annotation.
        NeedsAnnotation,
        // A reason of its own.
        Reason,
    }

    // Why a type could not be resolved. The message names the type of the parameter, which the resolver does not know, so it is written where the parameter is known.
    internal readonly record struct JSTypeResolutionFailure(JSTypeResolutionFailureKind Kind, string? Reason = null);

    // A node, or the failure that says why there is none.
    internal readonly record struct JSTypeResolution
    {
        private JSTypeResolution(JSMarshalerTypeNode? node, JSTypeResolutionFailure failure)
        {
            Node = node;
            Failure = failure;
        }

        public JSMarshalerTypeNode? Node { get; }

        public JSTypeResolutionFailure Failure { get; }

        public static implicit operator JSTypeResolution(JSMarshalerTypeNode node) => new(node, default);

        public static implicit operator JSTypeResolution(JSTypeResolutionFailure failure) => new(null, failure);
    }
}
