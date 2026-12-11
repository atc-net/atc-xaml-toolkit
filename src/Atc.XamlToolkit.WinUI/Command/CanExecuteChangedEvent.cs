namespace Atc.XamlToolkit.Command;

/// <summary>
/// The <c>CanExecuteChanged</c> event of the WinUI commands. It is raised on the thread of the
/// dispatcher queue the last handler was added on: a raise from another thread, such as a background
/// callback or the end of an <c>ExecuteAsync</c> awaited on a worker, is queued there, as a control
/// must not be touched from another thread. Without such a queue, or once it has shut down, the
/// handlers run on the calling thread.
/// </summary>
internal sealed class CanExecuteChangedEvent
{
    private readonly Lock handlersLock = new();
    private EventHandler? handlers;
    private volatile DispatcherQueue? subscriberQueue;

    public void Add(EventHandler? value)
    {
        if (value is null)
        {
            return;
        }

        if (GetQueueOfCurrentThread() is { } queue)
        {
            subscriberQueue = queue;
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
        var queue = subscriberQueue;
        if (queue is not null &&
            !queue.HasThreadAccess &&
            queue.TryEnqueue(() => Invoke(sender)))
        {
            return;
        }

        Invoke(sender);
    }

    private static DispatcherQueue? GetQueueOfCurrentThread()
    {
        try
        {
            return DispatcherQueue.GetForCurrentThread();
        }
        catch (COMException)
        {
            // Without the Windows App SDK runtime, as in some test runs.
            return null;
        }
    }

    private void Invoke(object sender)
        => Volatile.Read(ref handlers)?.Invoke(sender, EventArgs.Empty);
}