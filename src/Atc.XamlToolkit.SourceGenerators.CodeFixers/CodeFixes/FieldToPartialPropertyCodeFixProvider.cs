namespace Atc.XamlToolkit.SourceGenerators.CodeFixers.CodeFixes;

/// <summary>
/// Converts a field that can be a partial property (<c>AtcXamlToolkit0041</c>, <c>AtcXamlToolkit0042</c>) into one, as
/// the refactoring does: <c>[DependencyProperty] private double value;</c> becomes <c>[DependencyProperty] public partial
/// double Value { get; set; }</c>.
/// </summary>
/// <remarks>
/// The rules are off by default: a project turns them on to move to partial properties, and <c>dotnet format analyzers
/// --diagnostics AtcXamlToolkit0041 AtcXamlToolkit0042</c> runs the Fix All over it. A field the conversion refuses gets no
/// fix and stays reported.
/// </remarks>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(FieldToPartialPropertyCodeFixProvider))]
[Shared]
public sealed class FieldToPartialPropertyCodeFixProvider : CodeFixProvider
{
    /// <summary>
    /// The equivalence key of the fix of both rules, so one Fix All converts the fields of both.
    /// </summary>
    internal const string EquivalenceKey = "AtcXamlToolkitConvertToPartialProperty";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
    [
        DiagnosticFactory.ObservablePropertyFieldCanBePartialPropertyDescriptor.Id,
        DiagnosticFactory.FrameworkElementFieldCanBePartialPropertyDescriptor.Id,
    ];

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider()
        => FieldToPartialPropertyFixAllProvider.Instance;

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
            if (root.FindNode(diagnostic.Location.SourceSpan).FirstAncestorOrSelf<FieldDeclarationSyntax>() is not { } fieldDeclaration ||
                await FieldConversions.CreateAsync(document, semanticModel, fieldDeclaration, context.CancellationToken).ConfigureAwait(false) is not { } conversion)
            {
                continue;
            }

            var solution = document.Project.Solution;
            context.RegisterCodeFix(
                CodeAction.Create(
                    $"Convert to partial property '{conversion.PropertyName}'",
                    cancellationToken => FieldConversions.ApplyAsync(solution, [conversion], cancellationToken),
                    EquivalenceKey),
                diagnostic);
        }
    }
}