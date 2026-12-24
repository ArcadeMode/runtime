// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.InteropServices.JavaScript;

namespace Microsoft.Interop.JavaScript
{
    // The shape of the type at the root, as NoSpanAndTaskMixingResolver needs it: it is decided by the type alone, also where the type cannot be marshaled.
    internal enum JSRootShape
    {
        Other,
        Span,
        Task,
    }

    // What the generator knows about a parameter or a return value: what its type and JSMarshalAs annotation resolve to.
    internal record JSMarshallingInfo(MarshallingInfo Inner, JSTypeResolution Resolution, JSRootShape Shape) : MarshallingInfo
    {
        // The annotation is Missing for a type without a JSMarshalAs attribute.
        public static JSMarshallingInfo Create(JSTypeInfo typeInfo, JSTypeArgument annotation)
        {
            return new JSMarshallingInfo(NoMarshallingInfo.Instance, JSTypeResolver.Resolve(typeInfo, annotation), typeInfo switch
            {
                JSSpanTypeInfo when JSTypeResolver.IsDescribed(typeInfo) => JSRootShape.Span,
                JSTaskTypeInfo when JSTypeResolver.IsDescribed(typeInfo) => JSRootShape.Task,
                _ => JSRootShape.Other,
            });
        }

        public static JSMarshallingInfo CreateMissing(JSTypeInfo typeInfo) => Create(typeInfo, new JSTypeArgument(JSTypeFlags.Missing, new(ImmutableArray<JSTypeArgument>.Empty)));

        private SequenceEqualImmutableArray<TypePositionInfo> _elementDependencies = new(ImmutableArray<TypePositionInfo>.Empty);
        public override IEnumerable<TypePositionInfo> ElementDependencies => _elementDependencies;

        public JSMarshallingInfo AddElementDependencies(IEnumerable<TypePositionInfo> elementDependencies)
        {
            return this with { _elementDependencies = _elementDependencies.Array.AddRange(elementDependencies).ToSequenceEqual() };
        }
    }

    // One type argument of a JSType: JSType.Promise<JSType.Array<JSType.Number>> has the argument Array, whose argument is Number.
    internal sealed record JSTypeArgument(JSTypeFlags Type, SequenceEqualImmutableArray<JSTypeArgument> Arguments);
}