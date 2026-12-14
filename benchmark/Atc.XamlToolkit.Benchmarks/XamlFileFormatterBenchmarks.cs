namespace Atc.XamlToolkit.Benchmarks;

/// <summary>
/// <see cref="XamlFileFormatter.FormatText"/> on a document that needs formatting and on one that is already
/// formatted, the common case in a <c>check</c> run: on top of <see cref="XamlStylerService.StyleDocument"/> it
/// formats until the output is stable and runs the content guard.
/// </summary>
[MemoryDiagnoser]
public class XamlFileFormatterBenchmarks
{
    private readonly XamlFileFormatter formatter = new();
    private readonly XamlStylerSettings settings = new(new XamlStylerOptions());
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
        formatted = formatter.FormatText(unformatted, settings).FormattedText!;
    }

    [Benchmark(Baseline = true)]
    public XamlFormatResult FormatAFormattedDocument()
        => formatter.FormatText(formatted, settings);

    [Benchmark]
    public XamlFormatResult FormatAnUnformattedDocument()
        => formatter.FormatText(unformatted, settings);
}