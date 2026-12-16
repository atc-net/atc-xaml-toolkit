namespace Atc.XamlToolkit.Benchmarks;

/// <summary>
/// <see cref="XamlStylerService.StyleDocument"/> on a document that needs formatting and on one that is already
/// formatted.
/// </summary>
[MemoryDiagnoser]
public class XamlStylerBenchmarks
{
    private readonly XamlStylerService service = new(new XamlStylerOptions());
    private string unformatted = string.Empty;
    private string formatted = string.Empty;

    [Params(100)]
    public int ElementCount { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var builder = new StringBuilder();
        builder.Append("<UserControl xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" x:Class=\"Benchmark.View\"><StackPanel>");

        for (var i = 0; i < ElementCount; i++)
        {
            builder.Append(CultureInfo.InvariantCulture, $"<TextBox Text=\"{{Binding Value{i}}}\" Margin=\"4\" x:Name=\"Box{i}\" Grid.Row=\"{i}\" HorizontalAlignment=\"Left\" Width=\"200\"/>");
        }

        builder.Append("</StackPanel></UserControl>");

        unformatted = builder.ToString();
        formatted = service.StyleDocument(unformatted);
    }

    [Benchmark(Baseline = true)]
    public string StyleAFormattedDocument()
        => service.StyleDocument(formatted);

    [Benchmark]
    public string StyleAnUnformattedDocument()
        => service.StyleDocument(unformatted);

    /// <summary>
    /// What a settings object of its own costs: XamlFileFormatter makes a service per settings it has not seen.
    /// </summary>
    /// <returns>The formatted document.</returns>
    [Benchmark]
    public string CreateAServiceAndStyleASmallDocument()
        => new XamlStylerService(new XamlStylerOptions()).StyleDocument("<Grid><TextBlock Text=\"a\" Grid.Row=\"1\" Margin=\"4\" /></Grid>");
}