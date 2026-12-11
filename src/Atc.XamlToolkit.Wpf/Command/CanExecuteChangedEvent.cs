namespace Atc.XamlToolkit.Command;

/// <summary>
/// The <c>CanExecuteChanged</c> event of the WPF commands. A handler is added to
/// <see cref="CommandManager.RequerySuggested"/>, which WPF also raises on its own after input, and
/// the command keeps it alive, because <c>RequerySuggested</c> holds its handlers weakly.
/// </summary>
/// <remarks>
/// <c>CommandManager</c> is per thread: <see cref="CommandManager.InvalidateRequerySuggested"/> raises
/// <c>RequerySuggested</c> for the handlers added on the calling thread only. A raise from another
/// thread, such as a background callback or the end of an <c>ExecuteAsync</c> awaited on a worker, is
/// therefore queued to the dispatcher of the thread the last handler was added on.
/// </remarks>
internal sealed class CanExecuteChangedEvent
{
    private readonly Lock handlersLock = new();
    private EventHandler? handlers;
    private volatile Dispatcher? subscriberDispatcher;

    public void Add(EventHandler? value)
    {
        if (value is null)
        {
            return;
        }

        if (Dispatcher.FromThread(Thread.CurrentThread) is { } dispatcher)
        {
            subscriberDispatcher = dispatcher;
        }

        lock (handlersLock)
        {
            handlers = (EventHandler?)Delegate.Combine(handlers, value);
        }

        CommandManager.RequerySuggested += value;
    }

    public void Remove(EventHandler? value)
    {
        if (value is null)
        {
            return;
        }

        lock (handlersLock)
        {
            handlers = (EventHandler?)Delegate.Remove(handlers, value);
        }

        CommandManager.RequerySuggested -= value;
    }

    public void Raise()
    {
        var dispatcher = subscriberDispatcher;
        if (dispatcher is null ||
            dispatcher.CheckAccess() ||
            dispatcher.HasShutdownStarted)
        {
            CommandManager.InvalidateRequerySuggested();
            return;
        }

        _ = dispatcher.BeginInvoke(CommandManager.InvalidateRequerySuggested);
    }
}