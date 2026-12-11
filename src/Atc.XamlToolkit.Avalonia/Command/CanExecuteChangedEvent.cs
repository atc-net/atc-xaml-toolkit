namespace Atc.XamlToolkit.Command;

/// <summary>
/// The <c>CanExecuteChanged</c> event of the Avalonia commands. It is raised on the thread of the
/// dispatcher the last handler was added on: a raise from another thread, such as a background
/// callback or the end of an <c>ExecuteAsync</c> awaited on a worker, is queued there, as a control
/// must not be touched from another thread. Without such a dispatcher, or once it has shut down, the
/// handlers run on the calling thread.
/// </summary>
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

        // FromThread, unlike Dispatcher.CurrentDispatcher, does not create a dispatcher for the thread.
        if (Dispatcher.FromThread(Thread.CurrentThread) is { } dispatcher)
        {
            subscriberDispatcher = dispatcher;
        }

        lock (handlersLock)
        {
            handlers = (EventHandler?)Delegate.Combine(handlers, value);
        }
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
    }

    public void Raise(object sender)
    {
        var dispatcher = subscriberDispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            // A dispatcher that has shut down aborts new work straight away.
            var operation = dispatcher.InvokeAsync(() => Invoke(sender));
            if (operation.Status != DispatcherOperationStatus.Aborted)
            {
                return;
            }
        }

        Invoke(sender);
    }

    private void Invoke(object sender)
        => Volatile.Read(ref handlers)?.Invoke(sender, EventArgs.Empty);
}