// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace Microsoft.Interop.JavaScript
{
    internal enum JSSignatureResolutionFailureKind
    {
        // A method that takes a Span cannot return a Task: the view is only valid during the call and the Task completes later.
        SpanAndTask,
    }

    // Why a signature is not supported as a whole, whatever its elements resolve to. The element is the one that the diagnostic is about.
    internal readonly record struct JSSignatureResolutionFailure(JSSignatureResolutionFailureKind Kind, TypePositionInfo Element);

    // The elements of a signature, each with the resolution of its own type, and the failure of the signature as a whole.
    // A signature can have both: an element that needs an annotation next to a Span and a Task.
    internal readonly record struct JSSignatureResolution(SequenceEqualImmutableArray<TypePositionInfo> Elements, JSSignatureResolutionFailure? Failure);
}
