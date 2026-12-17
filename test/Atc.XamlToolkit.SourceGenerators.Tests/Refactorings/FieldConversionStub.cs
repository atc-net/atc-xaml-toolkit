namespace Atc.XamlToolkit.SourceGenerators.Tests.Refactorings;

/// <summary>
/// A conversion that is only its spans, to check which conversions <see cref="FieldConversions.Conflict"/> keeps apart.
/// </summary>
/// <param name="DeclarationDocumentId">The document of the field declaration.</param>
/// <param name="DeclarationSpan">The span of the field declaration.</param>
/// <param name="Replacements">The references the conversion replaces.</param>
internal sealed record FieldConversionStub(
    DocumentId DeclarationDocumentId,
    Microsoft.CodeAnalysis.Text.TextSpan DeclarationSpan,
    IReadOnlyList<FieldReferenceReplacement> Replacements) : IFieldConversion
{
    /// <inheritdoc />
    public string PropertyName => "Name";

    /// <inheritdoc />
    public Microsoft.CodeAnalysis.CSharp.Syntax.PropertyDeclarationSyntax CreateDeclaration(
        Microsoft.CodeAnalysis.CSharp.Syntax.FieldDeclarationSyntax field)
        => throw new NotSupportedException();
}