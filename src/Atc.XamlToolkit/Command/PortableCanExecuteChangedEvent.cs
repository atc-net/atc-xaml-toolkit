namespace Atc.XamlToolkit.Command;

/// <summary>
/// The <c>CanExecuteChanged</c> event of the portable commands. Each handler is raised on the
/// <see cref="SynchronizationContext"/> of the thread it was added on: at once when the raise comes from that
/// thread, else through <see cref="SynchronizationContext.Post"/>. WPF, WinUI and Avalonia each install one on
/// their UI thread, so a raise from a background thread reaches a control on its own thread.
/// </summary>
/// <remarks>
/// A handler added on a thread without a <see cref="SynchronizationContext"/>, as in a unit test, is raised at
/// once on the calling thread. The thread is told by its id, as a UI thread may not show the same context instance
/// each time.
/// </remarks>
internal sealed class PortableCanExecuteChangedEvent
{
    private readonly Lock handlersLock = new();
    private readonly List<Subscriber> subscribers = [];

    public void Add(EventHandler? value)
    {
        if (value is null)
        {
            return;
        }

        var subscriber = new Subscriber(
            value,
            SynchronizationContext.Current,
            Environment.CurrentManagedThreadId);

        lock (handlersLock)
        {
            subscribers.Add(subscriber);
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
            var index = subscribers.FindLastIndex(x => x.Handler.Equals(value));
            if (index >= 0)
            {
                subscribers.RemoveAt(index);
            }
        }
    }

    public void Raise(object sender)
    {
        Subscriber[] snapshot;

        lock (handlersLock)
        {
            snapshot = [.. subscribers];
        }

        var threadId = Environment.CurrentManagedThreadId;

        foreach (var subscriber in snapshot)
        {
            if (subscriber.Context is null ||
                subscriber.ThreadId == threadId)
            {
                subscriber.Handler(sender, EventArgs.Empty);
            }
            else
            {
                subscriber.Context.Post(
                    _ => subscriber.Handler(sender, EventArgs.Empty),
                    state: null);
            }
        }
    }

    private sealed record Subscriber(
        EventHandler Handler,
        SynchronizationContext? Context,
        int ThreadId);
}