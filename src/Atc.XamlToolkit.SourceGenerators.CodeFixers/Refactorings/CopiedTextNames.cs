namespace Atc.XamlToolkit.SourceGenerators.CodeFixers.Refactorings;

/// <summary>
/// Finds a field named in a string of a toolkit attribute: the generators copy such text into the code they write
/// (the callbacks of an <c>[ObservableProperty]</c>, the <c>CanExecute</c> of a <c>[RelayCommand]</c>, the callbacks
/// of a <c>[DependencyProperty]</c>), where a partial property has no field of that name. A <c>nameof</c> is a
/// reference, which a conversion updates. A display text is written into the generated code as a string, so a word in
/// it names nothing.
/// </summary>
internal static class CopiedTextNames
{
    /// <summary>
    /// The arguments the generators write only inside a string literal: the <c>Category</c> and <c>Description</c> of a
    /// property attribute, and the labels of <c>[PropertyDisplay]</c> (its constructor's parameters included).
    /// </summary>
    private static readonly string[] DisplayTextArgumentNames = ["Category", "Description", "DisplayName", "GroupName"];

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
            if (attribute.GetToolkitAttributeName() is null ||
                attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken) is not AttributeSyntax { ArgumentList: { } argumentList })
            {
                continue;
            }

            for (var i = 0; i < argumentList.Arguments.Count; i++)
            {
                var argument = argumentList.Arguments[i];
                if (!IsDisplayText(attribute, argument, i) &&
                    argument
                        .DescendantTokens()
                        .Any(x => x.Kind() is SyntaxKind.StringLiteralToken or SyntaxKind.SingleLineRawStringLiteralToken or SyntaxKind.MultiLineRawStringLiteralToken &&
                                  NamesTheField(x.ValueText, field.Name)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Whether the argument is a display text: by its name, or by the constructor parameter it is given for.
    /// </summary>
    private static bool IsDisplayText(
        AttributeData attribute,
        AttributeArgumentSyntax argument,
        int index)
    {
        var name = argument.NameEquals?.Name.Identifier.ValueText
                   ?? argument.NameColon?.Name.Identifier.ValueText
                   ?? GetParameterName(attribute, index);

        return name is not null &&
               DisplayTextArgumentNames.Contains(name, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The name of the constructor parameter a positional argument is given for; the last for a <c>params</c> array.
    /// </summary>
    private static string? GetParameterName(
        AttributeData attribute,
        int index)
        => attribute.AttributeConstructor?.Parameters is { Length: > 0 } parameters
            ? parameters[Math.Min(index, parameters.Length - 1)].Name
            : null;

    private static bool NamesTheField(
        string text,
        string fieldName)
        => SyntaxFactory
            .ParseTokens(text)
            .Any(x => x.IsKind(SyntaxKind.IdentifierToken) &&
                      string.Equals(x.ValueText, fieldName, StringComparison.Ordinal));
}