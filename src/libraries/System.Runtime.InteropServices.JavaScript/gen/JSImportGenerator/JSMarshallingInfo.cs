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
        public static JSMarshallingInfo Create(JSTypeInfo typeInfo, JSTypeAnnotation annotation)
        {
            return new JSMarshallingInfo(NoMarshallingInfo.Instance, JSTypeResolver.Resolve(typeInfo, annotation), typeInfo switch
            {
                JSSpanTypeInfo when JSTypeResolver.IsDescribed(typeInfo) => JSRootShape.Span,
                JSTaskTypeInfo when JSTypeResolver.IsDescribed(typeInfo) => JSRootShape.Task,
                _ => JSRootShape.Other,
            });
        }

        public static JSMarshallingInfo CreateMissing(JSTypeInfo typeInfo) => Create(typeInfo, new JSSimpleAnnotation(JSTypeFlags.Missing));

        private SequenceEqualImmutableArray<TypePositionInfo> _elementDependencies = new(ImmutableArray<TypePositionInfo>.Empty);
        public override IEnumerable<TypePositionInfo> ElementDependencies => _elementDependencies;

        public JSMarshallingInfo AddElementDependencies(IEnumerable<TypePositionInfo> elementDependencies)
        {
            return this with { _elementDependencies = _elementDependencies.Array.AddRange(elementDependencies).ToSequenceEqual() };
        }
    }

    // The JSMarshalAs annotation of a parameter or a return value: a tree like the JSType classes it names, one record per shape.
    // The parser builds the case that matches the class, so a Promise always has its result and an Array its element, and a simple JS type has no children.
    internal abstract record JSTypeAnnotation
    {
        private protected JSTypeAnnotation()
        {
        }

        // The JS type that the annotation names. The leaf rules read it for any annotation: a Promise, an Array and a Function name a JS type that no leaf accepts.
        public abstract JSTypeFlags Type { get; }
    }

    // A JS type without type arguments: JSType.Number, JSType.String, JSType.MemoryView and so on, and Missing for a type without the attribute.
    // A Promise, an Array or a Function is never simple, the parser builds the case for it.
    internal sealed record JSSimpleAnnotation : JSTypeAnnotation
    {
        public JSSimpleAnnotation(JSTypeFlags type)
        {
            Type = type;
        }

        public override JSTypeFlags Type { get; }
    }

    // JSType.Promise<T>: the annotation of the result.
    internal sealed record JSPromiseAnnotation(JSTypeAnnotation Result) : JSTypeAnnotation
    {
        public override JSTypeFlags Type => JSTypeFlags.Promise;
    }

    // JSType.Array<T>: the JS type of the element. Nothing reads what an element names below its own JS type, so only that is kept.
    internal sealed record JSArrayAnnotation(JSTypeFlags Element) : JSTypeAnnotation
    {
        public override JSTypeFlags Type => JSTypeFlags.Array;
    }

    // JSType.Function<T...>: the annotations of the arguments and, for a Func, of the result as the last one.
    internal sealed record JSFunctionAnnotation(SequenceEqualImmutableArray<JSTypeAnnotation> Arguments) : JSTypeAnnotation
    {
        public override JSTypeFlags Type => JSTypeFlags.Function;
    }
}