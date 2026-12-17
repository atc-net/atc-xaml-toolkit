namespace Atc.XamlToolkit.SourceGenerators.Tests.XUnitTestBase;

/// <summary>
/// The diagnostics already reported, for a Fix All, by the document they are in (see
/// <see cref="CodeActionTestRunner"/>).
/// </summary>
/// <param name="diagnostics">The diagnostics of the project.</param>
internal sealed class KnownDiagnosticProvider(ImmutableArray<Diagnostic> diagnostics) : FixAllContext.DiagnosticProvider
{
    /// <inheritdoc />
    public override Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(
        Document document,
        CancellationToken cancellationToken)
        => Task.FromResult(diagnostics.Where(x => string.Equals(x.Location.SourceTree?.FilePath, document.FilePath, StringComparison.Ordinal)));

    /// <inheritdoc />
    public override Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(
        Project project,
        CancellationToken cancellationToken)
        => Task.FromResult(Enumerable.Empty<Diagnostic>());

    /// <inheritdoc />
    public override Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(
        Project project,
        CancellationToken cancellationToken)
        => Task.FromResult(diagnostics.Where(x => x.Location.SourceTree is { } tree && project.GetDocument(tree) is not null));
}