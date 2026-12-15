namespace Atc.XamlToolkit.Benchmarks;

/// <summary>
/// The <see cref="ViewModelGenerator"/> on a compilation of view models: a first run, and a run after an edit
/// to one file, as an IDE makes on every keystroke. Next to the view models, the compilation can hold partial
/// classes with a base class and no toolkit attribute, as the code-behind of views; the generator has nothing
/// to do for them.
/// </summary>
[MemoryDiagnoser]
public class ViewModelGeneratorBenchmarks
{
    private static readonly CSharpParseOptions ParseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview);

    private CSharpCompilation compilation = null!;
    private CSharpCompilation editedCompilation = null!;
    private GeneratorDriver warmDriver = null!;

    [Params(200)]
    public int ClassCount { get; set; }

    [Params(0, 1000)]
    public int OtherClassCount { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var syntaxTrees = Enumerable
            .Range(0, ClassCount)
            .Select(i => CSharpSyntaxTree.ParseText(CreateViewModel(i, "Name"), ParseOptions))
            .Concat(Enumerable
                .Range(0, OtherClassCount)
                .Select(i => CSharpSyntaxTree.ParseText(CreateOtherClass(i), ParseOptions)))
            .ToList();

        compilation = CSharpCompilation.Create(
            "Benchmark",
            syntaxTrees,
            GetReferences(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        editedCompilation = compilation.ReplaceSyntaxTree(
            syntaxTrees[0],
            CSharpSyntaxTree.ParseText(CreateViewModel(0, "Title"), ParseOptions));

        warmDriver = CreateDriver().RunGenerators(compilation);

        var generatedCount = warmDriver.GetRunResult().GeneratedTrees.Length;
        if (generatedCount != ClassCount)
        {
            throw new InvalidOperationException($"The generator made {generatedCount} files for {ClassCount} view models.");
        }
    }

    [Benchmark(Baseline = true)]
    public GeneratorDriver FirstRun()
        => CreateDriver().RunGenerators(compilation);

    [Benchmark]
    public GeneratorDriver RunAfterAnEdit()
        => warmDriver.RunGenerators(editedCompilation);

    private static GeneratorDriver CreateDriver()
        => CSharpGeneratorDriver.Create(
            [new ViewModelGenerator().AsSourceGenerator()],
            parseOptions: ParseOptions,
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: false));

    private static List<MetadataReference> GetReferences()
    {
        var paths = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var toolkit = typeof(ObservableObject).Assembly;
        paths.Add(toolkit.Location);

        foreach (var name in toolkit.GetReferencedAssemblies())
        {
            paths.Add(Assembly.Load(name).Location);
        }

        return paths
            .Where(x => x.Length > 0)
            .Select(x => (MetadataReference)MetadataReference.CreateFromFile(x))
            .ToList();
    }

    private static string CreateOtherClass(int index)
        => $$"""
            namespace Benchmark.Views;

            public partial class View{{index.ToString(CultureInfo.InvariantCulture)}} : System.Collections.ObjectModel.Collection<string>
            {
                public View{{index.ToString(CultureInfo.InvariantCulture)}}()
                {
                    Add("Item");
                }
            }
            """;

    private static string CreateViewModel(
        int index,
        string firstPropertyName)
    {
        var fieldName = char.ToLowerInvariant(firstPropertyName[0]) + firstPropertyName[1..];

        return $$"""
            using Atc.XamlToolkit.Mvvm;

            namespace Benchmark.ViewModels;

            public partial class ViewModel{{index.ToString(CultureInfo.InvariantCulture)}} : ObservableObject
            {
                [ObservableProperty]
                private string {{fieldName}} = string.Empty;

                [ObservableProperty]
                [NotifyPropertyChangedFor(nameof(Total))]
                private int count;

                [ObservableProperty]
                [NotifyPropertyChangedFor(nameof(Total))]
                private decimal price;

                public decimal Total => Count * Price;
            }
            """;
    }
}