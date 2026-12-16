namespace Atc.XamlToolkit.Avalonia.Tests.XUnitTestTypes;

/// <summary>
/// An Avalonia dispatcher running its main loop on its own thread, standing in for an application's
/// UI thread without touching the shared headless application.
/// </summary>
internal sealed class DispatcherThread : IDisposable
{
    private readonly CancellationTokenSource stop = new();
    private readonly Thread thread;

    public DispatcherThread()
    {
        using var started = new ManualResetEventSlim();
        Dispatcher? dispatcher = null;

        thread = new Thread(() =>
        {
            dispatcher = Dispatcher.CurrentDispatcher;
            started.Set();
            dispatcher.MainLoop(stop.Token);
        })
        {
            IsBackground = true,
        };

        thread.Start();
        started.Wait(CancellationToken.None);

        Dispatcher = dispatcher!;
    }

    public Dispatcher Dispatcher { get; }

    public Thread Thread => thread;

    /// <summary>
    /// Shuts the dispatcher down and waits until it has finished. Called from another thread,
    /// InvokeShutdown returns once the shutdown has started; the rest runs when the main loop
    /// unwinds, and ShutdownFinished is raised before the thread ends.
    /// </summary>
    public void ShutDown()
    {
        Dispatcher.InvokeShutdown();

        if (!thread.Join(TimeSpan.FromSeconds(10)))
        {
            throw new TimeoutException("The dispatcher did not finish shutting down.");
        }
    }

    /// <summary>
    /// Keeps the UI thread busy until the returned gate is set, so work queued meanwhile waits.
    /// </summary>
    /// <returns>The gate to set to release the UI thread.</returns>
    public ManualResetEventSlim Block()
    {
        var gate = new ManualResetEventSlim();
        using var blocked = new ManualResetEventSlim();

        Dispatcher.Post(() =>
        {
            blocked.Set();
            gate.Wait(CancellationToken.None);
        });

        blocked.Wait(CancellationToken.None);
        return gate;
    }

    public void Dispose()
    {
        stop.Cancel();
        Dispatcher.Post(static () => { });
        thread.Join(TimeSpan.FromSeconds(10));
        stop.Dispose();
    }
}