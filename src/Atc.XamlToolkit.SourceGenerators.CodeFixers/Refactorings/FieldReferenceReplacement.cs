namespace Atc.XamlToolkit.SourceGenerators.CodeFixers.Refactorings;

/// <summary>
/// A reference to a field and the property reference that takes its place.
/// </summary>
/// <param name="DocumentId">The document of the reference.</param>
/// <param name="Span">The span of the reference: a name, a member access or a member binding.</param>
/// <param name="Replacement">The property reference.</param>
internal sealed record FieldReferenceReplacement(
    DocumentId DocumentId,
    TextSpan Span,
    SyntaxNode Replacement);