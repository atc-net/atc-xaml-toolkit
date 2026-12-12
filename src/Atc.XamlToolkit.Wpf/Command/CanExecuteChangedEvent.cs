namespace Atc.XamlToolkit.Command;

/// <summary>
/// The <c>CanExecuteChanged</c> event of the WPF commands. A handler is added to
/// <see cref="CommandManager.RequerySuggested"/>, which WPF raises on its own after input, and
/// the command keeps it alive, because <c>RequerySuggested</c> holds its handlers weakly.
/// </summary>
/// <remarks>
/// <see cref="Raise"/> raises the handlers of this command only, and not the requery of every command in the
/// window that <see cref="CommandManager.InvalidateRequerySuggested"/> is. Each handler is raised on the
/// dispatcher of the thread it was added on, at <see cref="DispatcherPriority.Background"/> as the requery is,
/// and raises that come before the dispatcher runs it make one call. A handler added on a thread without a
/// dispatcher is raised at once on the calling thread.
/// </remarks>
internal sealed class CanExecuteChangedEvent
{
    private readonly Lock handlersLock = new();
    private readonly List<Subscriber> subscribers = [];
    private readonly HashSet<Dispatcher> pendingDispatchers = [];

    public void Add(EventHandler? value)
    {
        if (value is null)
        {
            return;
        }

        var dispatcher = Dispatcher.FromThread(Thread.CurrentThread);

        lock (handlersLock)
        {
            subscribers.Add(new Subscriber(value, dispatcher));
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
            var index = subscribers.FindLastIndex(x => x.Handler.Equals(value));
            if (index >= 0)
            {
                subscribers.RemoveAt(index);
            }
        }

        CommandManager.RequerySuggested -= value;
    }

    public void Raise(object sender)
    {
        Subscriber[] snapshot;
        var dispatchersToQueue = new List<Dispatcher>();

        lock (handlersLock)
        {
            snapshot = [.. subscribers];

            foreach (var dispatcher in snapshot.Select(x => x.Dispatcher).OfType<Dispatcher>().Distinct())
            {
                if (!dispatcher.HasShutdownStarted &&
                    pendingDispatchers.Add(dispatcher))
                {
                    dispatchersToQueue.Add(dispatcher);
                }
            }
        }

        foreach (var subscriber in snapshot.Where(x => x.Dispatcher is null))
        {
            subscriber.Handler(sender, EventArgs.Empty);
        }

        foreach (var dispatcher in dispatchersToQueue)
        {
            _ = dispatcher.BeginInvoke(
                DispatcherPriority.Background,
                () => RaiseOn(dispatcher, sender));
        }
    }

    private void RaiseOn(
        Dispatcher dispatcher,
        object sender)
    {
        Subscriber[] snapshot;

        lock (handlersLock)
        {
            _ = pendingDispatchers.Remove(dispatcher);
            snapshot = [.. subscribers.Where(x => x.Dispatcher == dispatcher)];
        }

        foreach (var subscriber in snapshot)
        {
            subscriber.Handler(sender, EventArgs.Empty);
        }
    }

    private sealed record Subscriber(
        EventHandler Handler,
        Dispatcher? Dispatcher);
}