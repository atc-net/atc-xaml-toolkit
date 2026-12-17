namespace Atc.XamlToolkit.SourceGenerators.CodeFixers.Refactorings;

/// <summary>
/// Finds a field named in a string of a toolkit attribute: the generators copy such text into the code they write
/// (the callbacks of an <c>[ObservableProperty]</c>, the <c>CanExecute</c> of a <c>[RelayCommand]</c>, the callbacks
/// of a <c>[DependencyProperty]</c>), where a partial property has no field of that name. A <c>nameof</c> is a
/// reference, which a conversion updates.
/// </summary>
internal static class CopiedTextNames
{
    /// <summary>
    /// Whether a toolkit attribute of the field's class, or of one of its members, names the field in a string.
    /// </summary>
    /// <param name="field">The field.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><c>true</c> when copied text names the field.</returns>
    public static bool NameTheField(
        IFieldSymbol field,
        CancellationToken cancellationToken)
    {
        var type = field.ContainingType;
        var attributes = type
            .GetAttributes()
            .Concat(type.GetMembers().SelectMany(x => x.GetAttributes()));

        foreach (var attribute in attributes)
        {
            if (attribute.GetToolkitAttributeName() is not null &&
                attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken) is AttributeSyntax { ArgumentList: { } argumentList } &&
                argumentList
                    .DescendantTokens()
                    .Any(x => x.Kind() is SyntaxKind.StringLiteralToken or SyntaxKind.SingleLineRawStringLiteralToken or SyntaxKind.MultiLineRawStringLiteralToken &&
                              NamesTheField(x.ValueText, field.Name)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool NamesTheField(
        string text,
        string fieldName)
        => SyntaxFactory
            .ParseTokens(text)
            .Any(x => x.IsKind(SyntaxKind.IdentifierToken) &&
                      string.Equals(x.ValueText, fieldName, StringComparison.Ordinal));
}