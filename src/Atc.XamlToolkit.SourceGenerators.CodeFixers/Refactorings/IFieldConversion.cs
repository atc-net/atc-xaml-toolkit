namespace Atc.XamlToolkit.SourceGenerators.CodeFixers.Refactorings;

/// <summary>
/// The conversion of an attributed field into a partial property: the declaration that takes the field's place, and
/// the replacements of the field's references. <see cref="FieldConversions.ApplyAsync"/> applies several at once.
/// </summary>
internal interface IFieldConversion
{
    /// <summary>
    /// Gets the name of the property.
    /// </summary>
    string PropertyName { get; }

    /// <summary>
    /// Gets the document of the field declaration.
    /// </summary>
    DocumentId DeclarationDocumentId { get; }

    /// <summary>
    /// Gets the span of the field declaration in its document, as the conversion was worked out.
    /// </summary>
    TextSpan DeclarationSpan { get; }

    /// <summary>
    /// Gets the references of the field and what takes the place of each.
    /// </summary>
    IReadOnlyList<FieldReferenceReplacement> Replacements { get; }

    /// <summary>
    /// Writes the partial property that takes the place of the field.
    /// </summary>
    /// <param name="field">The field declaration, with the replacements inside it already made, such as a
    /// <c>nameof</c> of another converted field in its attributes.</param>
    /// <returns>The property declaration.</returns>
    PropertyDeclarationSyntax CreateDeclaration(FieldDeclarationSyntax field);
}