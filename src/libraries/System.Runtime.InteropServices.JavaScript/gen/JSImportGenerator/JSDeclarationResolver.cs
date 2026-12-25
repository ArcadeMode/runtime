// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices.JavaScript;

namespace Microsoft.Interop.JavaScript
{
    // Resolves a method as a whole: its declaration, and its elements (the parameters and the return value), which it resolves with the type resolver.
    // Every rule that decides whether a method can be generated is applied here, and each failure is reported: none stops the others from being found.
    // The failure of an element stays with the element.
    internal static class JSDeclarationResolver
    {
        public static JSDeclarationResolution Resolve(JSMethodDeclaration declaration, ImmutableArray<TypePositionInfo> elements)
        {
            ImmutableArray<TypePositionInfo> resolved = ImmutableArray.CreateRange(elements, ResolveElement);
            ImmutableArray<JSDeclarationResolutionFailure> failures = FindDeclarationFailures(declaration);
            if (FindSpanAndTaskFailure(resolved) is { } spanAndTask)
            {
                failures = failures.Add(spanAndTask);
            }
            return new JSDeclarationResolution(resolved.ToSequenceEqual(), failures.ToSequenceEqual());
        }

        // The rules about the declaration of the method, and not about its types.
        private static ImmutableArray<JSDeclarationResolutionFailure> FindDeclarationFailures(JSMethodDeclaration declaration)
        {
            ImmutableArray<JSDeclarationResolutionFailure>.Builder failures = ImmutableArray.CreateBuilder<JSDeclarationResolutionFailure>();

            // JSImport has no body and is partial, JSExport has a body and is not
            if (declaration.IsGeneric
                || declaration.HasBody != declaration.IsExport
                || !declaration.IsStatic
                || declaration.IsPartial == declaration.IsExport)
            {
                failures.Add(new JSDeclarationResolutionFailure(JSDeclarationResolutionFailureKind.InvalidShape));
            }
            if (declaration.NonPartialContainingType is not null)
            {
                failures.Add(new JSDeclarationResolutionFailure(JSDeclarationResolutionFailureKind.ContainingTypeNotPartial));
            }
            if (declaration.ReturnsByRef)
            {
                failures.Add(new JSDeclarationResolutionFailure(JSDeclarationResolutionFailureKind.RefReturn));
            }
            return failures.ToImmutable();
        }

        private static TypePositionInfo ResolveElement(TypePositionInfo element)
        {
            if (element.MarshallingAttributeInfo is not JSUnresolvedMarshallingInfo unresolved)
            {
                return element;
            }

            // a rule about where the element is, not about its type: it is decided before the type, and instead of it
            JSTypeResolution resolution = HasInOutRef(element)
                ? new JSTypeResolutionFailure(JSTypeResolutionFailureKind.Reason, SR.InOutRefNotSupported)
                : JSTypeResolver.Resolve(unresolved.TypeInfo, unresolved.Annotation);
            return element with { MarshallingAttributeInfo = new JSMarshallingInfo(resolution) };
        }

        // out of scope for Net7.0
        private static bool HasInOutRef(TypePositionInfo element)
        {
            return !element.IsManagedReturnPosition && (element.IsByRef || element.ByValueContentsMarshalKind != ByValueContentsMarshalKind.Default);
        }

        // A Span and a Task are only a conflict where both resolve; an element that cannot be marshaled is reported for that.
        private static JSDeclarationResolutionFailure? FindSpanAndTaskFailure(ImmutableArray<TypePositionInfo> elements)
        {
            bool hasSpan = false;
            TypePositionInfo? taskReturn = null;
            foreach (TypePositionInfo element in elements)
            {
                if (element.MarshallingAttributeInfo is not JSMarshallingInfo { Resolution.Node: { } node })
                {
                    continue;
                }
                hasSpan |= node is JSViewNode { ViewKind: MarshalerKind.Span };
                if (node is JSTaskNode && element.IsManagedReturnPosition)
                {
                    taskReturn = element;
                }
            }

            return hasSpan && taskReturn is not null ? new JSDeclarationResolutionFailure(JSDeclarationResolutionFailureKind.SpanAndTask, taskReturn) : null;
        }
    }
}
