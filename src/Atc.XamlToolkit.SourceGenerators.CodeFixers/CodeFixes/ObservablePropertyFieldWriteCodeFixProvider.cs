namespace Atc.XamlToolkit.SourceGenerators.CodeFixers.CodeFixes;

/// <summary>
/// Sets the property of an <c>[ObservableProperty]</c> where its field is written (<c>AtcXamlToolkit0033</c>), so the
/// generated setter runs: <c>name = value</c> becomes <c>Name = value</c>, and <c>this.count++</c> becomes
/// <c>this.Count++</c>.
/// </summary>
/// <remarks>
/// The analyzer names the property to set only where the property can take the write, and the fix is offered only
/// there: not for a ref or out argument or a member of a struct field (a property gives a copy), and not in the
/// property's own partial hooks or a method its callbacks name, which run in its setter. Where a local or parameter has
/// the property's name, the property is set as <c>this.Name</c>.
/// </remarks>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ObservablePropertyFieldWriteCodeFixProvider))]
[Shared]
public sealed class ObservablePropertyFieldWriteCodeFixProvider : CodeFixProvider
{
    private const string EquivalenceKey = "AtcXamlToolkit0033SetTheProperty";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        [DiagnosticFactory.ObservablePropertyFieldWrittenDescriptor.Id];

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider()
        => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var document = context.Document;
        var root = await document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var semanticModel = await document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null || semanticModel is null)
        {
            return;
        }

        foreach (var diagnostic in context.Diagnostics)
        {
            if (!diagnostic.Properties.TryGetValue(ObservablePropertyFieldWriteAnalyzer.PropertyToSetKey, out var propertyName) ||
                propertyName is null ||
                root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true) is not ExpressionSyntax fieldReference ||
                semanticModel.GetSymbolInfo(fieldReference, context.CancellationToken).Symbol is not IFieldSymbol field ||
                PropertyReferences.Create(semanticModel, fieldReference, field, propertyName, context.CancellationToken) is not { } propertyReference)
            {
                continue;
            }

            context.RegisterCodeFix(
                CodeAction.Create(
                    $"Set the property '{propertyName}'",
                    _ => Task.FromResult(document.WithSyntaxRoot(root.ReplaceNode(fieldReference, propertyReference))),
                    EquivalenceKey),
                diagnostic);
        }
    }
}