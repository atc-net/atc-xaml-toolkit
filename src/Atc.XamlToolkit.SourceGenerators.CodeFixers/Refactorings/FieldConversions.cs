namespace Atc.XamlToolkit.SourceGenerators.CodeFixers.Refactorings;

/// <summary>
/// Works out the conversion of an attributed field into a partial property, and applies conversions: one, for the
/// refactoring and the code fix, or many at once, for Fix All.
/// </summary>
internal static class FieldConversions
{
    /// <summary>
    /// Works out the conversion of the field the declaration declares, by its toolkit attribute.
    /// </summary>
    /// <param name="document">The document of the declaration.</param>
    /// <param name="semanticModel">The semantic model of the document.</param>
    /// <param name="fieldDeclaration">The field declaration.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The conversion; <c>null</c> when the field cannot become a partial property.</returns>
    public static async Task<IFieldConversion?> CreateAsync(
        Document document,
        SemanticModel semanticModel,
        FieldDeclarationSyntax fieldDeclaration,
        CancellationToken cancellationToken)
    {
        // [ObservableProperty] beside [DependencyProperty] or [StyledProperty] is left out; that property is the field's.
        if (fieldDeclaration.Declaration.Variables.Count > 0 &&
            semanticModel.GetDeclaredSymbol(fieldDeclaration.Declaration.Variables[0], cancellationToken) is IFieldSymbol field &&
            DependencyPropertyConversion.GetPropertyAttribute(field) is not null)
        {
            return await DependencyPropertyConversion
                .CreateAsync(document, semanticModel, fieldDeclaration, cancellationToken)
                .ConfigureAwait(false);
        }

        return await PartialPropertyConversion
            .CreateAsync(document, semanticModel, fieldDeclaration, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Puts each conversion's partial property in place of its field and its property references in place of the
    /// field's, one rewrite per document. The conversions must not <see cref="Conflict"/>.
    /// </summary>
    /// <param name="solution">The solution the conversions were worked out in.</param>
    /// <param name="conversions">The conversions.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The solution with the fields converted.</returns>
    public static async Task<Solution> ApplyAsync(
        Solution solution,
        IReadOnlyList<IFieldConversion> conversions,
        CancellationToken cancellationToken)
    {
        var documentIds = conversions
            .SelectMany(x => x.Replacements.Select(replacement => replacement.DocumentId).Append(x.DeclarationDocumentId))
            .Distinct()
            .ToList();

        foreach (var documentId in documentIds)
        {
            var root = (await solution.GetDocument(documentId)!.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false))!;
            var replacements = conversions
                .SelectMany(x => x.Replacements)
                .Where(x => x.DocumentId == documentId)
                .ToDictionary(x => root.FindNode(x.Span, findInsideTrivia: true, getInnermostNodeForTie: true), x => x.Replacement);
            var declarations = new Dictionary<SyntaxNode, IFieldConversion>();

            foreach (var conversion in conversions.Where(x => x.DeclarationDocumentId == documentId))
            {
                if (root.FindNode(conversion.DeclarationSpan).FirstAncestorOrSelf<FieldDeclarationSyntax>() is { } fieldDeclaration)
                {
                    declarations.Add(fieldDeclaration, conversion);
                }
            }

            var newRoot = root.ReplaceNodes(
                replacements.Keys.Concat(declarations.Keys),
                (original, rewritten) => declarations.TryGetValue(original, out var conversion)
                    ? conversion.CreateDeclaration((FieldDeclarationSyntax)rewritten)
                    : replacements[original]);

            solution = solution.WithDocumentSyntaxRoot(documentId, newRoot);
        }

        return solution;
    }

    /// <summary>
    /// Whether two conversions cannot be applied together: they convert the same declaration, or a reference of one
    /// overlaps a reference of the other. A replacement is built from the reference as it was, so of two references
    /// that contain one another (<c>this.next.count</c> around <c>this.next</c>), one would drop the other's change. A
    /// reference inside the other's declaration is fine: the declaration is written from the field with it replaced.
    /// </summary>
    /// <param name="first">A conversion.</param>
    /// <param name="second">Another conversion.</param>
    /// <returns><c>true</c> when they conflict.</returns>
    public static bool Conflict(
        IFieldConversion first,
        IFieldConversion second)
    {
        if (first.DeclarationDocumentId == second.DeclarationDocumentId &&
            first.DeclarationSpan == second.DeclarationSpan)
        {
            return true;
        }

        foreach (var firstReplacement in first.Replacements)
        {
            foreach (var secondReplacement in second.Replacements)
            {
                if (firstReplacement.DocumentId == secondReplacement.DocumentId &&
                    firstReplacement.Span.OverlapsWith(secondReplacement.Span))
                {
                    return true;
                }
            }
        }

        return false;
    }
}