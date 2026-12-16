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
    /// <param name="targetClass">
    /// The class the property is generated in, when the attributes are written in another one,
    /// such as a DTO. An attribute whose name a type of that class's scope takes is then written
    /// with <c>global::</c> names.
    /// </param>
    public static void AddAttributesToCopy(
        this ISymbol symbol,
        SyntaxList<AttributeListSyntax> attributeLists,
        List<string> attributes,
        ISet<string> requiredNamespaces,
        Func<AttributeSyntax, bool>? isSkipped = null,
        INamedTypeSymbol? targetClass = null)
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

                if (CanBeCopiedAsWritten(attribute, attributeClass) &&
                    (targetClass is null || !IsNameTakenInTheScopeOf(targetClass, attribute, attributeClass)))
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

    /// <summary>
    /// The attribute's own name, without a namespace, alias or containing type, and literal
    /// arguments mean the same in any file that imports the attribute's namespace.
    /// </summary>
    private static bool CanBeCopiedAsWritten(
        AttributeSyntax attribute,
        INamedTypeSymbol attributeClass)
        => attribute.Name is IdentifierNameSyntax { Identifier.ValueText: var name } &&
           (string.Equals(name, attributeClass.Name, StringComparison.Ordinal) ||
            string.Equals(name + "Attribute", attributeClass.Name, StringComparison.Ordinal)) &&
           attributeClass.ContainingType is null &&
           (attribute.ArgumentList is null ||
            attribute.ArgumentList.Arguments.All(x => IsLiteral(x.Expression)));

    /// <summary>
    /// A short name finds the types of the class's scope before the types the usings import:
    /// those nested in the class, its containing types and their base classes, then those of its
    /// namespace and the enclosing ones. Either form of the name counts, as an attribute is looked
    /// up by both.
    /// </summary>
    private static bool IsNameTakenInTheScopeOf(
        INamedTypeSymbol targetClass,
        AttributeSyntax attribute,
        INamedTypeSymbol attributeClass)
    {
        var name = ((IdentifierNameSyntax)attribute.Name).Identifier.ValueText;
        string[] names = [name, name + "Attribute"];

        bool IsOtherType(INamespaceOrTypeSymbol container)
            => names.Any(x => container
                .GetTypeMembers(x)
                .Any(t => !SymbolEqualityComparer.Default.Equals(t, attributeClass)));

        for (var type = targetClass; type is not null; type = type.ContainingType)
        {
            for (var baseType = type; baseType is not null; baseType = baseType.BaseType)
            {
                if (IsOtherType(baseType))
                {
                    return true;
                }
            }
        }

        for (var ns = targetClass.ContainingNamespace; ns is not null; ns = ns.ContainingNamespace)
        {
            if (IsOtherType(ns))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsLiteral(ExpressionSyntax expression)
        => expression switch
        {
            LiteralExpressionSyntax => true,
            PrefixUnaryExpressionSyntax { Operand: LiteralExpressionSyntax } unary =>
                unary.IsKind(SyntaxKind.UnaryMinusExpression) ||
                unary.IsKind(SyntaxKind.UnaryPlusExpression),
            _ => false,
        };

    /// <summary>
    /// Returns true when the attribute may be applied to a property: its <c>AttributeUsage</c>, or that of a base
    /// class, allows properties, or it has none.
    /// </summary>
    /// <param name="attributeClass">The attribute class.</param>
    /// <returns>True when the attribute may be applied to a property.</returns>
    public static bool IsValidOnProperty(INamedTypeSymbol attributeClass)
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
            .Concat(attributeData.NamedArguments.Select(x => $"{x.Key} = {x.Value.ToQualifiedArgument()}"))
            .ToList();

        var name = attributeClass.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        return arguments.Count == 0
            ? name
            : $"{name}({string.Join(", ", arguments)})";
    }

    /// <summary>
    /// A null is cast to the parameter type, so that it does not make the constructor ambiguous.
    /// </summary>
    private static string ToConstructorArgument(
        TypedConstant argument,
        ITypeSymbol? parameterType)
        => argument.IsNull && parameterType is not null
            ? $"({parameterType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})null"
            : argument.ToQualifiedArgument();
}