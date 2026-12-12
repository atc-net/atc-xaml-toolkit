namespace Atc.XamlToolkit.Benchmarks;

/// <summary>
/// Runs the benchmarks the arguments select, for example <c>--filter *Messenger*</c>.
/// </summary>
public static class Program
{
    public static void Main(string[] args)
        => BenchmarkSwitcher
            .FromAssembly(typeof(Program).Assembly)
            .Run(args);
}