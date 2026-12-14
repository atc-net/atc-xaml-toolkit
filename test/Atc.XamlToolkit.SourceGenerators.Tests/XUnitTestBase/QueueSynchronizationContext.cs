namespace Atc.XamlToolkit.SourceGenerators.Tests.XUnitTestBase;

/// <summary>
/// A <see cref="SynchronizationContext"/> like a UI thread's: what is posted to it waits in a queue until the
/// thread that owns it runs it with <see cref="RunUntil"/>.
/// </summary>
internal sealed class QueueSynchronizationContext : SynchronizationContext
{
    private readonly System.Collections.Concurrent.ConcurrentQueue<(SendOrPostCallback Callback, object? State)> queue = new();
    private int postCount;

    public int PostCount => Volatile.Read(ref postCount);

    public override void Post(
        SendOrPostCallback d,
        object? state)
    {
        Interlocked.Increment(ref postCount);
        queue.Enqueue((d, state));
    }

    public override void Send(
        SendOrPostCallback d,
        object? state)
        => throw new NotSupportedException("The tests only post.");

    public override SynchronizationContext CreateCopy()
        => this;

    /// <summary>
    /// Runs the action with the context as the current one of the calling thread.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="action">The action.</param>
    public static void With(
        SynchronizationContext? context,
        Action action)
    {
        var previous = Current;
        SetSynchronizationContext(context);

        try
        {
            action();
        }
        finally
        {
            SetSynchronizationContext(previous);
        }
    }

    /// <summary>
    /// Runs what is posted, on the calling thread, until the task completes, and then what is still queued.
    /// </summary>
    /// <param name="task">The task to wait for.</param>
    public void RunUntil(Task task)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);

        while (!task.IsCompleted)
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException("The task did not complete.");
            }

            if (queue.TryDequeue(out var item))
            {
                item.Callback(item.State);
            }
            else
            {
                Thread.Sleep(1);
            }
        }

        while (queue.TryDequeue(out var item))
        {
            item.Callback(item.State);
        }
    }
}