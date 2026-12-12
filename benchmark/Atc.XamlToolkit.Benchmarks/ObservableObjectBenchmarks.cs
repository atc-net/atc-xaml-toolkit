namespace Atc.XamlToolkit.Benchmarks;

/// <summary>
/// Setting a property of an <see cref="ObservableObject"/>, with and without a <c>PropertyChanged</c> handler: by hand
/// through <c>Set</c>, and the way the generated setters raise, with cached event args.
/// </summary>
[MemoryDiagnoser]
public class ObservableObjectBenchmarks
{
    private readonly CountItem withoutHandler = new();
    private readonly CountItem withHandler = new();
    private readonly CachedArgsItem cachedWithoutHandler = new();
    private readonly CachedArgsItem cachedWithHandler = new();
    private int value;

    [GlobalSetup]
    public void Setup()
    {
        withHandler.PropertyChanged += (_, _) => { };
        cachedWithHandler.PropertyChanged += (_, _) => { };
    }

    [Benchmark(Baseline = true)]
    public void SetWithoutHandler()
        => withoutHandler.Count = ++value;

    [Benchmark]
    public void SetWithHandler()
        => withHandler.Count = ++value;

    [Benchmark]
    public void SetWithCachedArgsWithoutHandler()
        => cachedWithoutHandler.Count = ++value;

    [Benchmark]
    public void SetWithCachedArgsWithHandler()
        => cachedWithHandler.Count = ++value;
}