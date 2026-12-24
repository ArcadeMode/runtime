// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Immutable;
using System.Runtime.InteropServices.JavaScript;

namespace Microsoft.Interop.JavaScript
{
    // Resolves the elements of a signature, the parameters and the return value, with the type resolver and applies the rules that need all of them.
    // The failure of an element stays with the element, and does not stop the others from being resolved: each is reported.
    internal static class JSSignatureResolver
    {
        public static JSSignatureResolution Resolve(ImmutableArray<TypePositionInfo> elements)
        {
            ImmutableArray<TypePositionInfo> resolved = ImmutableArray.CreateRange(elements, ResolveElement);
            return new JSSignatureResolution(resolved.ToSequenceEqual(), FindFailure(resolved));
        }

        private static TypePositionInfo ResolveElement(TypePositionInfo element)
        {
            return element.MarshallingAttributeInfo is JSUnresolvedMarshallingInfo unresolved
                ? element with { MarshallingAttributeInfo = new JSMarshallingInfo(JSTypeResolver.Resolve(unresolved.TypeInfo, unresolved.Annotation)) }
                : element;
        }

        // A Span and a Task are only a conflict where both resolve; an element that cannot be marshaled is reported for that.
        private static JSSignatureResolutionFailure? FindFailure(ImmutableArray<TypePositionInfo> elements)
        {
            bool hasSpan = false;
            int taskReturn = -1;
            for (int i = 0; i < elements.Length; i++)
            {
                if (elements[i].MarshallingAttributeInfo is not JSMarshallingInfo { Resolution.Node: { } node })
                {
                    continue;
                }
                hasSpan |= node is JSViewNode { ViewKind: MarshalerKind.Span };
                if (node is JSTaskNode && elements[i].IsManagedReturnPosition)
                {
                    taskReturn = i;
                }
            }

            return hasSpan && taskReturn >= 0 ? new JSSignatureResolutionFailure(JSSignatureResolutionFailureKind.SpanAndTask, taskReturn) : null;
        }
    }
}
