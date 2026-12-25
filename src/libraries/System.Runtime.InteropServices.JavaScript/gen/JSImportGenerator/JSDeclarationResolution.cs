// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace Microsoft.Interop.JavaScript
{
    internal enum JSDeclarationResolutionFailureKind
    {
        // The method is generic, not static, or has a body or a partial modifier that the attribute does not go with.
        InvalidShape,
        // A type around the method is not partial.
        ContainingTypeNotPartial,
        // The method returns by ref.
        RefReturn,
        // A method that takes a Span cannot return a Task: the view is only valid during the call and the Task completes later.
        SpanAndTask,
    }

    // Why a method is not supported as a whole, whatever its elements resolve to.
    // The element is the one that the diagnostic is about, where it is about an element of the signature.
    internal readonly record struct JSDeclarationResolutionFailure(JSDeclarationResolutionFailureKind Kind, TypePositionInfo? Element = null)
    {
        // The generators generate nothing for these methods: only the analyzer reports them.
        public bool SkipsGeneration => Kind != JSDeclarationResolutionFailureKind.SpanAndTask;
    }

    // The elements of a method, each with the resolution of its own type, and the failures of the method as a whole.
    // A method can have both: an element that needs an annotation next to a Span and a Task, or a generic method that has a ref return.
    internal readonly record struct JSDeclarationResolution(SequenceEqualImmutableArray<TypePositionInfo> Elements, SequenceEqualImmutableArray<JSDeclarationResolutionFailure> Failures);
}
