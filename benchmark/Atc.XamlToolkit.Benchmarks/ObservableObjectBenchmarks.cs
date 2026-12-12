namespace Atc.XamlToolkit.Benchmarks;

/// <summary>
/// Setting a property of an <see cref="ObservableObject"/>, with and without a <c>PropertyChanged</c> handler.
/// </summary>
[MemoryDiagnoser]
public class ObservableObjectBenchmarks
{
    private readonly CountItem withoutHandler = new();
    private readonly CountItem withHandler = new();
    private int value;

    [GlobalSetup]
    public void Setup()
        => withHandler.PropertyChanged += (_, _) => { };

    [Benchmark(Baseline = true)]
    public void SetWithoutHandler()
        => withoutHandler.Count = ++value;

    [Benchmark]
    public void SetWithHandler()
        => withHandler.Count = ++value;
}