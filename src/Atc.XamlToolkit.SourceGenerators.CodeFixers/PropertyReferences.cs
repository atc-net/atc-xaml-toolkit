namespace Atc.XamlToolkit.SourceGenerators.CodeFixers;

/// <summary>
/// Writes a reference to the property of an <c>[ObservableProperty]</c> in place of a reference to its field.
/// </summary>
internal static class PropertyReferences
{
    /// <summary>
    /// The reference to the property that takes the place of the field reference: the field's name replaced with the
    /// property's, or <c>this.</c> and the property's name where a local or parameter of that name hides the property.
    /// </summary>
    /// <param name="semanticModel">The semantic model of the document, whose compilation has the property.</param>
    /// <param name="fieldReference">The field reference: a name, a member access, or a member binding (<c>?.name</c>).</param>
    /// <param name="field">The field.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The property reference; <c>null</c> when none binds to the property.</returns>
    public static ExpressionSyntax? Create(
        SemanticModel semanticModel,
        ExpressionSyntax fieldReference,
        IFieldSymbol field,
        string propertyName,
        CancellationToken cancellationToken)
    {
        // In a null-conditional access (other?.name = value) the member is bound on the type of the object before '?'.
        if (fieldReference is MemberBindingExpressionSyntax { Name: IdentifierNameSyntax boundName } memberBinding)
        {
            var bindsToTheProperty = memberBinding.Parent?.Parent is ConditionalAccessExpressionSyntax conditionalAccess &&
                                     semanticModel.GetTypeInfo(conditionalAccess.Expression, cancellationToken).Type is { } receiverType &&
                                     IsTheProperty(semanticModel.LookupSymbols(fieldReference.SpanStart, receiverType, propertyName).FirstOrDefault(), field, propertyName);

            return bindsToTheProperty ? memberBinding.WithName(Rename(boundName, propertyName)) : null;
        }

        ExpressionSyntax[] candidates = fieldReference switch
        {
            IdentifierNameSyntax identifierName => [Rename(identifierName, propertyName), ThisMember(identifierName, propertyName)],
            MemberAccessExpressionSyntax { Name: IdentifierNameSyntax name } memberAccess => [memberAccess.WithName(Rename(name, propertyName))],
            _ => [],
        };

        foreach (var candidate in candidates)
        {
            var symbol = semanticModel
                .GetSpeculativeSymbolInfo(fieldReference.SpanStart, candidate, SpeculativeBindingOption.BindAsExpression)
                .Symbol;

            if (IsTheProperty(symbol, field, propertyName))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>
    /// The name with another identifier, its trivia kept.
    /// </summary>
    /// <param name="identifierName">The name.</param>
    /// <param name="name">The identifier to give it.</param>
    /// <returns>The renamed name.</returns>
    public static IdentifierNameSyntax Rename(
        IdentifierNameSyntax identifierName,
        string name)
        => identifierName.WithIdentifier(
            SyntaxFactory.Identifier(
                identifierName.Identifier.LeadingTrivia,
                name,
                identifierName.Identifier.TrailingTrivia));

    private static bool IsTheProperty(
        ISymbol? symbol,
        IFieldSymbol field,
        string propertyName)
        => symbol is IPropertySymbol property &&
           string.Equals(property.Name, propertyName, StringComparison.Ordinal) &&
           SymbolEqualityComparer.Default.Equals(property.ContainingType.OriginalDefinition, field.ContainingType.OriginalDefinition);

    private static MemberAccessExpressionSyntax ThisMember(
        IdentifierNameSyntax identifierName,
        string name)
        => SyntaxFactory
            .MemberAccessExpression(
                SyntaxKind.SimpleMemberAccessExpression,
                SyntaxFactory.ThisExpression(),
                SyntaxFactory.IdentifierName(name))
            .WithTriviaFrom(identifierName);
}