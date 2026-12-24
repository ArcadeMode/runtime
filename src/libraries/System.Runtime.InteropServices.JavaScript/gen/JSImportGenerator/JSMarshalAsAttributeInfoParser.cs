// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;
using Microsoft.CodeAnalysis;

namespace Microsoft.Interop.JavaScript
{
    internal sealed class JSMarshalAsAttributeParser : IMarshallingInfoAttributeParser, IUseSiteAttributeParser
    {
        private readonly INamedTypeSymbol _jsMarshalAsAttribute;
        private readonly INamedTypeSymbol? _jsType;

        public JSMarshalAsAttributeParser(Compilation compilation)
        {
            _jsMarshalAsAttribute = compilation.GetTypeByMetadataName(Constants.JSMarshalAsAttribute)!.ConstructUnboundGenericType();
            _jsType = compilation.GetTypeByMetadataName(Constants.JSType);
        }
        public bool CanParseAttributeType(INamedTypeSymbol attributeType) => attributeType.IsGenericType && SymbolEqualityComparer.Default.Equals(_jsMarshalAsAttribute, attributeType.ConstructUnboundGenericType());
        public MarshallingInfo ParseAttribute(AttributeData attributeData, ITypeSymbol type, int indirectionDepth, UseSiteAttributeProvider useSiteAttributes, GetMarshallingInfoCallback marshallingInfoCallback)
        {
            JSTypeAnnotation annotation = ParseJSType(attributeData.AttributeClass!.TypeArguments[0]);
            if (annotation.Type == JSTypeFlags.None)
            {
                return JSUnresolvedMarshallingInfo.CreateMissing(JSTypeInfo.CreateJSTypeInfoForTypeSymbol(type));
            }

            return new JSUnresolvedMarshallingInfo(JSTypeInfo.CreateJSTypeInfoForTypeSymbol(type), annotation);
        }

        // A JS type is one of the classes nested in JSType, such as JSType.Number or JSType.Promise<T>, whose type arguments are JS types again.
        // Anything else is None: a C# type such as string or int[], a type parameter, or a type that doesn't exist.
        // None keeps its position, so an annotation with an argument of the wrong kind still has the right number of arguments.
        // The arity of Promise, Array and Function is fixed by the JSType classes; a type argument count that none of them has is None as well.
        private JSTypeAnnotation ParseJSType(ITypeSymbol type)
        {
            if (type is not INamedTypeSymbol { TypeKind: not TypeKind.Error } namedType
                || !SymbolEqualityComparer.Default.Equals(namedType.ContainingType, _jsType)
                || !Enum.TryParse(namedType.Name, out JSTypeFlags jsType))
            {
                return new JSSimpleAnnotation(JSTypeFlags.None);
            }

            return (jsType, namedType.TypeArguments) switch
            {
                (JSTypeFlags.Promise, [var result]) => new JSPromiseAnnotation(ParseJSType(result)),
                (JSTypeFlags.Array, [var element]) => new JSArrayAnnotation(ParseJSType(element)),
                (JSTypeFlags.Function, var arguments) => new JSFunctionAnnotation(arguments.Select(ParseJSType).ToSequenceEqualImmutableArray()),
                (JSTypeFlags.Promise or JSTypeFlags.Array, _) => new JSSimpleAnnotation(JSTypeFlags.None),
                _ => new JSSimpleAnnotation(jsType),
            };
        }
        UseSiteAttributeData IUseSiteAttributeParser.ParseAttribute(AttributeData attributeData, IElementInfoProvider elementInfoProvider, GetMarshallingInfoCallback marshallingInfoCallback)
        {
            return new UseSiteAttributeData(0, NoCountInfo.Instance, attributeData);
        }
    }
}
