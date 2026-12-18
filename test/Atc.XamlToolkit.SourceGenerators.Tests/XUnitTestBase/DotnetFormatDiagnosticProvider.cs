namespace Atc.XamlToolkit.SourceGenerators.Tests.XUnitTestBase;

/// <summary>
/// The diagnostics of an analysis, by project, as <c>dotnet format</c> gives them to a Fix All (see
/// <see cref="CodeActionTestRunner"/>): a project is looked up as the object of the solution that was analysed, so a
/// solution that a fix has changed since finds none.
/// </summary>
/// <param name="diagnosticsByProject">The diagnostics of each project of the solution that was analysed.</param>
internal sealed class DotnetFormatDiagnosticProvider(IReadOnlyDictionary<Project, ImmutableArray<Diagnostic>> diagnosticsByProject) : FixAllContext.DiagnosticProvider
{
    /// <inheritdoc />
    public override Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(
        Document document,
        CancellationToken cancellationToken)
        => Task.FromResult(Find(document.Project).Where(x => string.Equals(x.Location.SourceTree?.FilePath, document.FilePath, StringComparison.Ordinal)));

    /// <inheritdoc />
    public override Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(
        Project project,
        CancellationToken cancellationToken)
        => Task.FromResult(Find(project));

    /// <inheritdoc />
    public override Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(
        Project project,
        CancellationToken cancellationToken)
        => Task.FromResult(Find(project));

    private IEnumerable<Diagnostic> Find(Project project)
        => diagnosticsByProject.TryGetValue(project, out var diagnostics) ? diagnostics : [];
}