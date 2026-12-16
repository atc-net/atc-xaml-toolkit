namespace Atc.XamlToolkit.SourceGenerators.Tests.XUnitTestBase;

/// <summary>
/// The toolkit's generators as an analyzer reference of a workspace project, which runs them as it builds the
/// compilation, as the IDE does with the generators of a package (see <see cref="CodeActionTestRunner"/>).
/// </summary>
internal sealed class ToolkitGeneratorsReference : AnalyzerReference
{
    private readonly ImmutableArray<ISourceGenerator> generators =
    [
        new ViewModelGenerator().AsSourceGenerator(),
        new FrameworkElementGenerator().AsSourceGenerator(),
        new ObservableDtoViewModelGenerator().AsSourceGenerator(),
    ];

    /// <inheritdoc />
    public override string? FullPath => null;

    /// <inheritdoc />
    public override object Id => nameof(ToolkitGeneratorsReference);

    /// <inheritdoc />
    public override string Display => "Atc.XamlToolkit.SourceGenerators";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticAnalyzer> GetAnalyzersForAllLanguages()
        => [];

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticAnalyzer> GetAnalyzers(
        string language)
        => [];

    /// <inheritdoc />
    public override ImmutableArray<ISourceGenerator> GetGeneratorsForAllLanguages()
        => generators;

    /// <inheritdoc />
    public override ImmutableArray<ISourceGenerator> GetGenerators(
        string language)
        => generators;
}