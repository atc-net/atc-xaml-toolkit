namespace Atc.XamlToolkit.WinUI.Tests.XUnitTestTypes;

/// <summary>
/// The UI thread with XAML that the window tests share, as the windows of an application do.
/// </summary>
/// <remarks>
/// XAML starts once, before the first window test, and stops after the last. When XAML stops and
/// starts again in the same process, dependency properties registered while it ran before lose
/// their metadata: their default values read as <see langword="false"/> or <see langword="null"/>,
/// and their property changed callbacks are not called. Starting XAML on several threads at once
/// stops the test process.
/// </remarks>
public sealed class XamlUiThread : IDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly DispatcherQueueThread ui = new();

    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed", Justification = "It is disposed on the UI thread, in Dispose.")]
    private readonly WindowsXamlManager xamlManager;

    public XamlUiThread()
        => xamlManager = Run(WindowsXamlManager.InitializeForCurrentThread);

    internal DispatcherQueue Queue => ui.Queue;

    /// <summary>
    /// Runs the function on the UI thread and returns its result. A UI thread that does not run it
    /// in time fails the test with a TimeoutException, instead of blocking the tests after it.
    /// </summary>
    /// <typeparam name="T">The type of the function's result.</typeparam>
    /// <param name="func">The function to run on the UI thread.</param>
    /// <returns>The result of the function.</returns>
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "The exception is rethrown on the calling thread.")]
    internal T Run<T>(Func<T> func)
    {
        var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);

        var enqueued = ui.Queue.TryEnqueue(() =>
        {
            try
            {
                result.SetResult(func());
            }
            catch (Exception ex)
            {
                result.SetException(ex);
            }
        });

        if (!enqueued)
        {
            throw new InvalidOperationException("The UI thread has shut down.");
        }

        return result.Task.WaitAsync(Timeout).GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        try
        {
            Run(() =>
            {
                xamlManager.Dispose();
                return true;
            });
        }
        finally
        {
            ui.Dispose();
        }
    }
}