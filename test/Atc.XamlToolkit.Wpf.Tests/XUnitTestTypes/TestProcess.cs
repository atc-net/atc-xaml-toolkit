namespace Atc.XamlToolkit.Wpf.Tests.XUnitTestTypes;

/// <summary>
/// Runs one test of this test program in a process of its own, for a test that needs something
/// a process can have only one of, such as a WPF <see cref="Application"/>.
/// </summary>
internal static class TestProcess
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(2);

    /// <summary>
    /// Runs the test method in a new process of this test program, with the environment variables given.
    /// </summary>
    /// <param name="testClass">The class of the test.</param>
    /// <param name="testMethod">The name of the test method.</param>
    /// <param name="environment">The environment variables the test reads.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The exit code of the process, 0 when the test passed, and what it wrote.</returns>
    public static async Task<(int ExitCode, string Output)> RunAsync(
        Type testClass,
        string testMethod,
        IReadOnlyDictionary<string, string> environment,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(testClass);
        ArgumentNullException.ThrowIfNull(environment);

        var start = new ProcessStartInfo(Path.ChangeExtension(testClass.Assembly.Location, ".exe"))
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        start.ArgumentList.Add("--filter-method");
        start.ArgumentList.Add($"{testClass.FullName}.{testMethod}");

        foreach (var (name, value) in environment)
        {
            start.Environment[name] = value;
        }

        using var process = Process.Start(start)
            ?? throw new InvalidOperationException($"The test program {start.FileName} did not start.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);

        var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
        var error = process.StandardError.ReadToEndAsync(timeout.Token);

        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }

        return (process.ExitCode, await output + await error);
    }
}