namespace Atc.XamlToolkit.SourceGenerators.Inspectors.Helpers;

/// <summary>
/// WPF checks the default value of a property when it registers the property: the value, boxed into the object of
/// the metadata, must be an instance of the property type, or <c>null</c> for a reference or nullable type. Else it
/// throws, and the static initializer of the class fails the first time the class is used. C# converts more than
/// that: an <c>int</c> compiles as the default value of a <c>double</c>, a <c>long</c>, a <c>long?</c>, a
/// <c>bool</c> or an enum, and none of them is one. Reported as <c>AtcXamlToolkit0040</c>.
/// </summary>
internal static class DefaultValueTypeInspector
{
    /// <summary>
    /// The type of the value the text gives, when a value of it is certainly not an instance of the property type.
    /// The text is bound where the attribute is, which sees the members of the class as the generated code does,
    /// also from an attribute on the class.
    /// </summary>
    /// <param name="semanticModel">The semantic model of the file the attribute is in.</param>
    /// <param name="attribute">The attribute that gives the default value.</param>
    /// <param name="text">The default value as the generated code writes it.</param>
    /// <param name="propertyType">The type of the property.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>
    /// The type of the value; <c>null</c> when the property can hold it, and when that cannot be known: the text
    /// does not bind (it may name a type only the generated file sees), or the value may be of a type derived from
    /// the one the text gives.
    /// </returns>
    public static ITypeSymbol? GetValueTypeThePropertyCannotHold(
        SemanticModel semanticModel,
        AttributeSyntax attribute,
        string text,
        ITypeSymbol propertyType,
        CancellationToken cancellationToken)
    {
        if (propertyType.TypeKind is TypeKind.Error or TypeKind.TypeParameter or TypeKind.Dynamic ||
            propertyType.SpecialType == SpecialType.System_Object ||
            ContainsTypeParameter(propertyType))
        {
            return null;
        }

        var expression = SyntaxFactory.ParseExpression(text);
        if (expression.ContainsDiagnostics)
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();

        var valueType = semanticModel
            .GetSpeculativeTypeInfo(attribute.SpanStart, expression, SpeculativeBindingOption.BindAsExpression)
            .Type;

        if (valueType is null or { TypeKind: TypeKind.Error or TypeKind.TypeParameter or TypeKind.Dynamic } ||
            ContainsTypeParameter(valueType))
        {
            return null;
        }

        return CanHold(semanticModel.Compilation, valueType, propertyType, IsOfExactlyItsType(expression))
            ? null
            : valueType;
    }

    /// <summary>
    /// A boxed value of the type is an instance of the property type, or may be one. A value of a reference type
    /// may be of a derived type, so a cast or unboxing conversion may succeed, unless the text makes a value of
    /// exactly its type.
    /// </summary>
    private static bool CanHold(
        Compilation compilation,
        ITypeSymbol valueType,
        ITypeSymbol propertyType,
        bool isOfExactlyItsType)
    {
        var conversion = compilation.ClassifyConversion(valueType, propertyType);

        if (conversion.IsIdentity ||
            conversion.IsBoxing ||
            (conversion.IsReference && (conversion.IsImplicit || !isOfExactlyItsType)) ||
            (conversion.IsUnboxing && !isOfExactlyItsType))
        {
            return true;
        }

        // A boxed T is an instance of T?, and a T? boxes as a T or as null.
        return (GetUnderlyingTypeOfNullable(propertyType) is { } underlyingPropertyType &&
                SymbolEqualityComparer.Default.Equals(underlyingPropertyType, valueType)) ||
               (GetUnderlyingTypeOfNullable(valueType) is { } underlyingValueType &&
                SymbolEqualityComparer.Default.Equals(underlyingValueType, propertyType));
    }

    /// <summary>
    /// A literal and a new object are of exactly the type they are written with.
    /// </summary>
    private static bool IsOfExactlyItsType(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized.Expression;
        }

        return expression is LiteralExpressionSyntax or
            InterpolatedStringExpressionSyntax or
            ObjectCreationExpressionSyntax or
            ArrayCreationExpressionSyntax or
            ImplicitArrayCreationExpressionSyntax;
    }

    private static ITypeSymbol? GetUnderlyingTypeOfNullable(ITypeSymbol type)
        => type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments.Length: 1 } nullable
            ? nullable.TypeArguments[0]
            : null;

    private static bool ContainsTypeParameter(ITypeSymbol type)
        => type switch
        {
            ITypeParameterSymbol => true,
            IArrayTypeSymbol array => ContainsTypeParameter(array.ElementType),
            IPointerTypeSymbol pointer => ContainsTypeParameter(pointer.PointedAtType),
            INamedTypeSymbol named => named.TypeArguments.Any(ContainsTypeParameter) ||
                                      (named.ContainingType is { } containingType && ContainsTypeParameter(containingType)),
            _ => false,
        };
}