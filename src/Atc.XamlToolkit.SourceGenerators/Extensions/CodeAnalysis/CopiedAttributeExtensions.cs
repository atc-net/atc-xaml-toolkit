namespace Atc.XamlToolkit.SourceGenerators.Extensions.CodeAnalysis;

/// <summary>
/// Copies the attributes of a field or property declaration to the property the generator
/// writes for it, in another file and maybe another namespace.
/// </summary>
internal static class CopiedAttributeExtensions
{
    private const string AttributeUsageAttributeFullName = "System.AttributeUsageAttribute";

    /// <summary>
    /// Adds the attributes to copy, without the brackets. An attribute whose arguments are all
    /// literals, written with its own name, is copied as written and its namespaces are added
    /// to <paramref name="requiredNamespaces"/>. Any other is written from its values with
    /// <c>global::</c> names, so that it does not depend on the usings, the namespace or the
    /// aliases of the file it is written in. An attribute for the backing field of a property,
    /// or one that cannot be put on a property, is not copied.
    /// </summary>
    /// <param name="symbol">The field or property the attributes are applied to.</param>
    /// <param name="attributeLists">The attribute lists of its declaration.</param>
    /// <param name="attributes">The list the attributes to copy are added to.</param>
    /// <param name="requiredNamespaces">The set the namespaces to import are added to.</param>
    /// <param name="isSkipped">Tells an attribute that is not copied, such as one of the generator's own.</param>
    public static void AddAttributesToCopy(
        this ISymbol symbol,
        SyntaxList<AttributeListSyntax> attributeLists,
        List<string> attributes,
        ISet<string> requiredNamespaces,
        Func<AttributeSyntax, bool>? isSkipped = null)
    {
        var attributeDataList = symbol.GetAttributes();

        foreach (var attributeList in attributeLists)
        {
            // [field: ...] on a property is for its backing field. On a field it is the
            // target the attribute has anyway.
            if (symbol is IPropertySymbol &&
                attributeList.Target?.Identifier.IsKind(SyntaxKind.FieldKeyword) == true)
            {
                continue;
            }

            foreach (var attribute in attributeList.Attributes)
            {
                if (isSkipped?.Invoke(attribute) == true)
                {
                    continue;
                }

                var attributeData = attributeDataList.FirstOrDefault(x =>
                    x.ApplicationSyntaxReference is { } reference &&
                    reference.SyntaxTree == attribute.SyntaxTree &&
                    reference.Span == attribute.Span);

                // An attribute that does not bind to the symbol, or does not resolve, is copied as written.
                if (attributeData?.AttributeClass is not { TypeKind: not TypeKind.Error } attributeClass ||
                    HasErrorArgument(attributeData))
                {
                    attributes.Add(attribute.ToString());
                    continue;
                }

                if (!IsValidOnProperty(attributeClass))
                {
                    continue;
                }

                if (CanBeCopiedAsWritten(attribute, attributeClass))
                {
                    attributes.Add(attribute.ToString());
                    attributeData.AddRequiredNamespacesTo(requiredNamespaces);
                }
                else
                {
                    attributes.Add(ToQualifiedAttribute(attributeData, attributeClass));
                }
            }
        }
    }

    private static bool HasErrorArgument(AttributeData attributeData)
        => attributeData.ConstructorArguments.Any(x => x.Kind == TypedConstantKind.Error) ||
           attributeData.NamedArguments.Any(x => x.Value.Kind == TypedConstantKind.Error);

    // The attribute's own name, without a namespace, alias or containing type, and literal
    // arguments mean the same in any file that imports the attribute's namespace.
    private static bool CanBeCopiedAsWritten(
        AttributeSyntax attribute,
        INamedTypeSymbol attributeClass)
        => attribute.Name is IdentifierNameSyntax { Identifier.ValueText: var name } &&
           (string.Equals(name, attributeClass.Name, StringComparison.Ordinal) ||
            string.Equals(name + "Attribute", attributeClass.Name, StringComparison.Ordinal)) &&
           attributeClass.ContainingType is null &&
           (attribute.ArgumentList is null ||
            attribute.ArgumentList.Arguments.All(x => IsLiteral(x.Expression)));

    private static bool IsLiteral(ExpressionSyntax expression)
        => expression switch
        {
            LiteralExpressionSyntax => true,
            PrefixUnaryExpressionSyntax { Operand: LiteralExpressionSyntax } unary =>
                unary.IsKind(SyntaxKind.UnaryMinusExpression) ||
                unary.IsKind(SyntaxKind.UnaryPlusExpression),
            _ => false,
        };

    private static bool IsValidOnProperty(INamedTypeSymbol attributeClass)
    {
        for (var type = attributeClass; type is not null; type = type.BaseType)
        {
            var usage = type
                .GetAttributes()
                .FirstOrDefault(x => x.AttributeClass?.ToDisplayString() == AttributeUsageAttributeFullName);

            if (usage is not null)
            {
                return usage.ConstructorArguments.Length == 0 ||
                       usage.ConstructorArguments[0].Value is not int validOn ||
                       (validOn & (int)AttributeTargets.Property) != 0;
            }
        }

        return true;
    }

    private static string ToQualifiedAttribute(
        AttributeData attributeData,
        INamedTypeSymbol attributeClass)
    {
        var parameters = attributeData.AttributeConstructor?.Parameters ?? ImmutableArray<IParameterSymbol>.Empty;

        var arguments = attributeData.ConstructorArguments
            .Select((x, i) => ToConstructorArgument(x, i < parameters.Length ? parameters[i].Type : null))
            .Concat(attributeData.NamedArguments.Select(x => $"{x.Key} = {ToArgument(x.Value)}"))
            .ToList();

        var name = attributeClass.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        return arguments.Count == 0
            ? name
            : $"{name}({string.Join(", ", arguments)})";
    }

    // A null is cast to the parameter type, so that it does not make the constructor ambiguous.
    private static string ToConstructorArgument(
        TypedConstant argument,
        ITypeSymbol? parameterType)
        => argument.IsNull && parameterType is not null
            ? $"({parameterType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})null"
            : ToArgument(argument);

    private static string ToArgument(TypedConstant argument)
    {
        if (argument.IsNull)
        {
            return "null";
        }

        switch (argument)
        {
            case { Kind: TypedConstantKind.Array, Type: IArrayTypeSymbol arrayType }:
            {
                var elementType = arrayType.ElementType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

                return argument.Values.IsEmpty
                    ? $"new {elementType}[0]"
                    : $"new {elementType}[] {{ {string.Join(", ", argument.Values.Select(ToArgument))} }}";
            }

            case { Kind: TypedConstantKind.Type, Value: ITypeSymbol typeValue }:
                return $"typeof({typeValue.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})";

            // A number of a type without a literal suffix keeps its type, for a parameter of type object.
            case { Kind: TypedConstantKind.Primitive } when IsNumberWithoutLiteralSuffix(argument.Type):
                return $"({argument.Type!.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})({argument.ToCSharpString()})";

            default:
                return argument.ToQualifiedCSharpString();
        }
    }

    private static bool IsNumberWithoutLiteralSuffix(ITypeSymbol? type)
        => type?.SpecialType is SpecialType.System_SByte
            or SpecialType.System_Byte
            or SpecialType.System_Int16
            or SpecialType.System_UInt16
            or SpecialType.System_UInt32
            or SpecialType.System_Int64
            or SpecialType.System_UInt64;
}