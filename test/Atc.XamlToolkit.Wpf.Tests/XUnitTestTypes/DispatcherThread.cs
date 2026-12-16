namespace Atc.XamlToolkit.Wpf.Tests.XUnitTestTypes;

/// <summary>
/// A WPF dispatcher running on its own STA thread, standing in for an application's UI thread.
/// </summary>
internal sealed class DispatcherThread : IDisposable
{
    private readonly Thread thread;

    public DispatcherThread()
    {
        using var started = new ManualResetEventSlim();
        Dispatcher? dispatcher = null;

        thread = new Thread(() =>
        {
            dispatcher = Dispatcher.CurrentDispatcher;
            started.Set();
            Dispatcher.Run();
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        started.Wait();

        Dispatcher = dispatcher!;
    }

    public Dispatcher Dispatcher { get; }

    public Thread Thread => thread;

    /// <summary>
    /// Keeps the UI thread busy until the returned gate is set, so work queued meanwhile waits.
    /// </summary>
    /// <returns>The gate to set to release the UI thread.</returns>
    public ManualResetEventSlim Block()
    {
        var gate = new ManualResetEventSlim();
        using var blocked = new ManualResetEventSlim();

        _ = Dispatcher.BeginInvoke(() =>
        {
            blocked.Set();
            gate.Wait();
        });

        blocked.Wait();
        return gate;
    }

    public void Dispose()
    {
        if (!Dispatcher.HasShutdownStarted)
        {
            Dispatcher.InvokeShutdown();
        }

        thread.Join(TimeSpan.FromSeconds(10));
    }
}