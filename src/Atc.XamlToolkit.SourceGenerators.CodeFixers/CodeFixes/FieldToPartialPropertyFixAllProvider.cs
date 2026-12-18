namespace Atc.XamlToolkit.SourceGenerators.CodeFixers.CodeFixes;

/// <summary>
/// Converts every field of the diagnostics in a document, project or solution that the conversion takes, in passes: a
/// pass applies the conversions that do not touch the same code, and the next works out the ones left again on its
/// result. <c>this.next.count</c> needs two: the conversion of <c>count</c> rewrites <c>this.next.count</c>, which holds
/// the <c>this.next</c> the conversion of <c>next</c> rewrites.
/// </summary>
/// <remarks>
/// The fields are marked with an annotation before the first pass, so a later pass finds them after the text around them
/// changed. A field the conversion refuses is left, and stays reported.
/// </remarks>
internal sealed class FieldToPartialPropertyFixAllProvider : FixAllProvider
{
    private const string TargetAnnotationKind = "AtcXamlToolkitPartialPropertyTarget";

    private FieldToPartialPropertyFixAllProvider()
    {
    }

    /// <summary>
    /// Gets the one instance.
    /// </summary>
    public static FieldToPartialPropertyFixAllProvider Instance { get; } = new();

    /// <inheritdoc />
    public override IEnumerable<FixAllScope> GetSupportedFixAllScopes()
        => [FixAllScope.Document, FixAllScope.Project, FixAllScope.Solution];

    /// <inheritdoc />
    public override async Task<CodeAction?> GetFixAsync(
        FixAllContext fixAllContext)
    {
        // dotnet format takes the key from the fix of the first diagnostic it finds, of any id: none when that field is
        // one the conversion refuses, which must not stop the run.
        if (fixAllContext.CodeActionEquivalenceKey is { } equivalenceKey &&
            !string.Equals(equivalenceKey, FieldToPartialPropertyCodeFixProvider.EquivalenceKey, StringComparison.Ordinal))
        {
            return null;
        }

        // dotnet format runs the Fix All of each project that references the package, all with the diagnostics found
        // before the first run, which a later run does not find in the solution the first changed. With none, the action
        // changes nothing: no action would be reported as "Unable to fix".
        var diagnostics = await GetDiagnosticsAsync(fixAllContext).ConfigureAwait(false);
        var solution = fixAllContext.Solution;
        return CodeAction.Create(
            "Convert to partial properties",
            cancellationToken => ConvertAsync(solution, diagnostics, cancellationToken),
            FieldToPartialPropertyCodeFixProvider.EquivalenceKey);
    }

    private static async Task<IReadOnlyList<Diagnostic>> GetDiagnosticsAsync(
        FixAllContext fixAllContext)
    {
        var diagnostics = new List<Diagnostic>();

        switch (fixAllContext.Scope)
        {
            case FixAllScope.Document when fixAllContext.Document is { } document:
                diagnostics.AddRange(await fixAllContext.GetDocumentDiagnosticsAsync(document).ConfigureAwait(false));
                break;
            case FixAllScope.Project:
                diagnostics.AddRange(await fixAllContext.GetAllDiagnosticsAsync(fixAllContext.Project).ConfigureAwait(false));
                break;
            case FixAllScope.Solution:
                foreach (var project in fixAllContext.Solution.Projects)
                {
                    diagnostics.AddRange(await fixAllContext.GetAllDiagnosticsAsync(project).ConfigureAwait(false));
                }

                break;
        }

        return diagnostics
            .Where(x => fixAllContext.DiagnosticIds.Contains(x.Id) && x.Location.IsInSource)
            .ToList();
    }

    private static async Task<Solution> ConvertAsync(
        Solution solution,
        IReadOnlyList<Diagnostic> diagnostics,
        CancellationToken cancellationToken)
    {
        (solution, var pending) = await MarkTargetsAsync(solution, diagnostics, cancellationToken).ConfigureAwait(false);

        while (pending.Count > 0)
        {
            var conversions = await CreateConversionsAsync(solution, pending, cancellationToken).ConfigureAwait(false);
            var accepted = new List<IFieldConversion>();
            var postponed = new HashSet<string>(StringComparer.Ordinal);

            foreach (var (target, conversion) in conversions)
            {
                if (accepted.Exists(x => FieldConversions.Conflict(x, conversion)))
                {
                    postponed.Add(target);
                }
                else
                {
                    accepted.Add(conversion);
                }
            }

            if (accepted.Count == 0)
            {
                break;
            }

            solution = await FieldConversions.ApplyAsync(solution, accepted, cancellationToken).ConfigureAwait(false);
            pending = pending
                .Where(x => postponed.Contains(x.Key))
                .ToDictionary(x => x.Key, x => x.Value, StringComparer.Ordinal);
        }

        return solution;
    }

    /// <summary>
    /// Puts an annotation of its own on the declaration of each diagnostic's field.
    /// </summary>
    /// <returns>The solution with the annotations, and the document of each annotation's data.</returns>
    private static async Task<(Solution Solution, Dictionary<string, DocumentId> Targets)> MarkTargetsAsync(
        Solution solution,
        IReadOnlyList<Diagnostic> diagnostics,
        CancellationToken cancellationToken)
    {
        var targets = new Dictionary<string, DocumentId>(StringComparer.Ordinal);

        foreach (var group in diagnostics.GroupBy(x => x.Location.SourceTree!))
        {
            var documentId = solution.GetDocumentId(group.Key) ??
                             solution.GetDocumentIdsWithFilePath(group.Key.FilePath).FirstOrDefault();
            if (documentId is null ||
                await solution.GetDocument(documentId)!.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false) is not { } root)
            {
                continue;
            }

            var declarations = group
                .Select(x => root.FindNode(x.Location.SourceSpan).FirstAncestorOrSelf<FieldDeclarationSyntax>())
                .OfType<FieldDeclarationSyntax>()
                .Distinct()
                .ToList();

            var newRoot = root.ReplaceNodes(
                declarations,
                (_, rewritten) =>
                {
                    var target = targets.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    targets.Add(target, documentId);
                    return rewritten.WithAdditionalAnnotations(new SyntaxAnnotation(TargetAnnotationKind, target));
                });

            solution = solution.WithDocumentSyntaxRoot(documentId, newRoot);
        }

        return (solution, targets);
    }

    /// <summary>
    /// The conversions of the pending fields that the conversion takes, in the order of the documents of the solution and
    /// of the fields in each.
    /// </summary>
    private static async Task<IReadOnlyList<(string Target, IFieldConversion Conversion)>> CreateConversionsAsync(
        Solution solution,
        Dictionary<string, DocumentId> pending,
        CancellationToken cancellationToken)
    {
        var conversions = new List<(string Target, IFieldConversion Conversion)>();
        var documentIds = new HashSet<DocumentId>(pending.Values);

        foreach (var documentId in solution.Projects.SelectMany(x => x.DocumentIds).Where(documentIds.Contains))
        {
            var document = solution.GetDocument(documentId)!;
            var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
            if (root is null || semanticModel is null)
            {
                continue;
            }

            foreach (var declaration in root.GetAnnotatedNodes(TargetAnnotationKind).OfType<FieldDeclarationSyntax>())
            {
                var target = declaration.GetAnnotations(TargetAnnotationKind).First().Data!;
                if (pending.ContainsKey(target) &&
                    await FieldConversions.CreateAsync(document, semanticModel, declaration, cancellationToken).ConfigureAwait(false) is { } conversion)
                {
                    conversions.Add((target, conversion));
                }
            }
        }

        return conversions;
    }
}