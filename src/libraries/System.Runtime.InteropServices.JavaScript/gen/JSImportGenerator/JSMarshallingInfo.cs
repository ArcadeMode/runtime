// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.InteropServices.JavaScript;

namespace Microsoft.Interop.JavaScript
{
    // What the parser knows about a parameter or a return value: its type and its JSMarshalAs annotation, Missing for a type without the attribute.
    // The parser sees one parameter at a time, so it cannot resolve them: JSSignatureResolver does, with the whole signature in view, and replaces this with a JSMarshallingInfo.
    // Nothing after the signature context is created sees one of these.
    internal sealed record JSUnresolvedMarshallingInfo(JSTypeInfo TypeInfo, JSTypeAnnotation Annotation) : MarshallingInfo
    {
        public static JSUnresolvedMarshallingInfo CreateMissing(JSTypeInfo typeInfo) => new(typeInfo, new JSSimpleAnnotation(JSTypeFlags.Missing));
    }

    // What the generator knows about a parameter or a return value: what its type and JSMarshalAs annotation resolve to.
    internal record JSMarshallingInfo(JSTypeResolution Resolution) : MarshallingInfo
    {
        // For an element that is made after the signature is resolved. The annotation is Missing for a type without a JSMarshalAs attribute.
        public static JSMarshallingInfo Create(JSTypeInfo typeInfo, JSTypeAnnotation annotation) => new(JSTypeResolver.Resolve(typeInfo, annotation));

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

    // JSType.Array<T>: the annotation of the element.
    internal sealed record JSArrayAnnotation(JSTypeAnnotation Element) : JSTypeAnnotation
    {
        public override JSTypeFlags Type => JSTypeFlags.Array;
    }

    // JSType.Function<T...>: the annotations of the arguments and, for a Func, of the result as the last one.
    internal sealed record JSFunctionAnnotation(SequenceEqualImmutableArray<JSTypeAnnotation> Arguments) : JSTypeAnnotation
    {
        public override JSTypeFlags Type => JSTypeFlags.Function;
    }
}