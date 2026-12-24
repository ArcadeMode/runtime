// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Immutable;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;

namespace Microsoft.Interop.JavaScript
{
    internal static class SignatureBindingHelpers
    {
        public static string CreateSignaturesArgument(ImmutableArray<TypePositionInfo> elements)
        {
            var writer = new IndentedTextWriter();
            writer.Write('[');
            bool first = true;
            foreach (TypePositionInfo element in elements.Where(static element => element.NativeIndex != TypePositionInfo.UnsetIndex).OrderBy(static element => element.NativeIndex))
            {
                if (!first)
                {
                    writer.Write(", ");
                }
                first = false;

                WriteBindingType(writer, JSGeneratorResolver.GetMarshallerTypeForBinding(element));
            }
            writer.Write(']');
            return writer.ToString();
        }

        // A leaf is written as the JSMarshalerType property, and a type with children as the call of the JSMarshalerType factory, e.g. Task(Array(Int32)).
        private static void WriteBindingType(IndentedTextWriter writer, JSMarshalerTypeNode node)
        {
            writer.Write(MarshalerKindName(node.Kind));
            if (node is not JSSimpleNode)
            {
                writer.Write('(');
                ImmutableArray<JSMarshalerTypeNode> children = node.Children;
                for (int i = 0; i < children.Length; i++)
                {
                    if (i > 0)
                    {
                        writer.Write(", ");
                    }
                    WriteBindingType(writer, children[i]);
                }
                writer.Write(')');
            }
        }

        private static string MarshalerKindName(MarshalerKind marshalerKind)
        {
            return Constants.JSMarshalerTypeGlobalDot + marshalerKind;
        }
    }
}
