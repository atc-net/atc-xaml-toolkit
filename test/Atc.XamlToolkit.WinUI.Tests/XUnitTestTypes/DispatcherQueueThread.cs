namespace Atc.XamlToolkit.WinUI.Tests.XUnitTestTypes;

/// <summary>
/// A WinUI dispatcher queue running on its own thread, standing in for an application's UI thread.
/// </summary>
internal sealed class DispatcherQueueThread : IDisposable
{
    private readonly DispatcherQueueController controller = DispatcherQueueController.CreateOnDedicatedThread();
    private Task? shutdown;

    public DispatcherQueueThread()
    {
        using var captured = new ManualResetEventSlim();
        Thread? thread = null;

        Queue.TryEnqueue(() =>
        {
            thread = Thread.CurrentThread;
            captured.Set();
        });

        captured.Wait();
        Thread = thread!;
    }

    public DispatcherQueue Queue => controller.DispatcherQueue;

    public Thread Thread { get; }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "The exception is rethrown on the calling thread.")]
    public T Run<T>(Func<T> func)
    {
        var result = new TaskCompletionSource<T>();

        Queue.TryEnqueue(() =>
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

        return result.Task.GetAwaiter().GetResult();
    }

    /// <summary>
    /// Keeps the UI thread busy until the returned gate is set, so work queued meanwhile waits.
    /// </summary>
    /// <returns>The gate to set to release the UI thread.</returns>
    public ManualResetEventSlim Block()
    {
        var gate = new ManualResetEventSlim();
        using var blocked = new ManualResetEventSlim();

        Queue.TryEnqueue(() =>
        {
            blocked.Set();
            gate.Wait();
        });

        blocked.Wait();
        return gate;
    }

    /// <summary>
    /// A queue can be shut down once; later calls return the same task.
    /// </summary>
    /// <returns>A <see cref="Task"/> that completes when the queue has shut down.</returns>
    public Task ShutdownAsync()
        => shutdown ??= controller.ShutdownQueueAsync().AsTask();

    public void Dispose()
        => ShutdownAsync().GetAwaiter().GetResult();
}