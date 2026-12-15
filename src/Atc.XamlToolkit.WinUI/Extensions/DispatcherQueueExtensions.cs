// ReSharper disable once CheckNamespace
namespace Microsoft.UI.Dispatching;

/// <summary>
/// Provides extension methods for the <see cref="DispatcherQueue"/> class to invoke actions based on thread access requirements.
/// </summary>
public static class DispatcherQueueExtensions
{
    /// <summary>
    /// Invokes the specified action on the dispatcher queue thread if required, otherwise executes it directly.
    /// </summary>
    /// <param name="dispatcherQueue">The dispatcher queue to use for invoking the action.</param>
    /// <param name="action">The action to be executed.</param>
    /// <param name="priority">The priority at which the action is invoked, if required. The default is <see cref="DispatcherQueuePriority.Normal"/>.</param>
    /// <returns>
    /// <see langword="true"/> when the action ran, or was queued to run on the dispatcher queue thread;
    /// <see langword="false"/> when the queue no longer accepts work (it is shutting down), so the action will never run.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="dispatcherQueue"/> or <paramref name="action"/> is null.</exception>
    /// <remarks>
    /// <b>Semantic difference vs WPF/Avalonia:</b> WinUI 3's <see cref="DispatcherQueue"/> has no synchronous-wait
    /// primitive, so when called from a background thread this method is <i>fire-and-forget</i> — it returns
    /// immediately after calling <see cref="DispatcherQueue.TryEnqueue(DispatcherQueuePriority, DispatcherQueueHandler)"/>
    /// without waiting for the action to run. WPF's and Avalonia's <c>InvokeIfRequired</c> block until the action
    /// completes. If you need WinUI to wait, use <see cref="InvokeAsyncIfRequired"/> and <c>await</c> the result.
    /// <para>
    /// If the dispatcher queue no longer accepts work (it is shutting down), the action is not run and
    /// <see langword="false"/> is returned, as <see cref="DispatcherQueue.TryEnqueue(DispatcherQueuePriority, DispatcherQueueHandler)"/>
    /// does. <see cref="InvokeAsyncIfRequired"/> and <see cref="BeginInvokeIfRequired"/> report that case by
    /// returning a canceled task.
    /// </para>
    /// </remarks>
    public static bool InvokeIfRequired(
        this DispatcherQueue dispatcherQueue,
        Action action,
        DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(dispatcherQueue);
        ArgumentNullException.ThrowIfNull(action);

        if (dispatcherQueue.HasThreadAccess)
        {
            action();
            return true;
        }

        return dispatcherQueue.TryEnqueue(priority, () => action());
    }

    /// <summary>
    /// Asynchronously invokes the specified action on the dispatcher queue thread if required, otherwise executes it directly.
    /// </summary>
    /// <param name="dispatcherQueue">The dispatcher queue to use for invoking the action.</param>
    /// <param name="action">The action to be executed.</param>
    /// <param name="priority">The priority at which the action is invoked, if required. The default is <see cref="DispatcherQueuePriority.Normal"/>.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="dispatcherQueue"/> or <paramref name="action"/> is null.</exception>
    /// <remarks>
    /// From another thread the action is queued, and the task completes when it has run. A caller
    /// that awaits the task goes on on the thread pool, not on the UI thread, unless it has a
    /// synchronization context of its own.
    /// </remarks>
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "OK")]
    public static async Task InvokeAsyncIfRequired(
        this DispatcherQueue dispatcherQueue,
        Action action,
        DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(dispatcherQueue);
        ArgumentNullException.ThrowIfNull(action);

        if (dispatcherQueue.HasThreadAccess)
        {
            action();
        }
        else
        {
            // Completed on the UI thread: a caller that awaits the task must not go on there.
            var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var enqueued = dispatcherQueue.TryEnqueue(priority, () =>
            {
                try
                {
                    action();
                    tcs.SetResult(true);
                }
                catch (Exception ex)
                {
                    tcs.SetException(ex);
                }
            });

            if (!enqueued)
            {
                // The queue is shutting down and will never run the action - cancel instead of waiting forever.
                tcs.TrySetCanceled();
            }

            await tcs.Task;
        }
    }

    /// <summary>
    /// Asynchronously begins invoking the specified action on the dispatcher queue thread if required, otherwise executes it directly.
    /// </summary>
    /// <param name="dispatcherQueue">The dispatcher queue to use for invoking the action.</param>
    /// <param name="action">The action to be executed.</param>
    /// <param name="priority">The priority at which the action is invoked, if required. The default is <see cref="DispatcherQueuePriority.Normal"/>.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="dispatcherQueue"/> or <paramref name="action"/> is null.</exception>
    /// <remarks>
    /// From another thread the action is queued, and the task completes when it has run. A caller
    /// that awaits the task goes on on the thread pool, not on the UI thread, unless it has a
    /// synchronization context of its own.
    /// </remarks>
    public static Task BeginInvokeIfRequired(
        this DispatcherQueue dispatcherQueue,
        Action action,
        DispatcherQueuePriority priority = DispatcherQueuePriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(dispatcherQueue);
        ArgumentNullException.ThrowIfNull(action);

        if (dispatcherQueue.HasThreadAccess)
        {
            action();
            return Task.CompletedTask;
        }

        // Completed on the UI thread: a caller that awaits the task must not go on there.
        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var enqueued = dispatcherQueue.TryEnqueue(priority, () =>
        {
            try
            {
                action();
                tcs.SetResult(true);
            }
#pragma warning disable CA1031 // Do not catch general exception types - Need to propagate all exceptions to caller
            catch (Exception ex)
#pragma warning restore CA1031 // Do not catch general exception types
            {
                tcs.SetException(ex);
            }
        });

        if (!enqueued)
        {
            // The queue is shutting down and will never run the action - cancel instead of never completing.
            tcs.TrySetCanceled();
        }

        return tcs.Task;
    }
}