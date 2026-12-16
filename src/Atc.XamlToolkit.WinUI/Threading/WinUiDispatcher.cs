namespace Atc.XamlToolkit.Threading;

/// <summary>
/// The WinUI <see cref="IUiDispatcher"/>: runs work on the UI thread through its
/// <see cref="DispatcherQueue"/>.
/// </summary>
/// <remarks>
/// <para>
/// Without a queue argument it uses the queue of the thread it is created on, so create it on the
/// UI thread; created on another thread, where there is no queue, it throws
/// <see cref="InvalidOperationException"/>. Once the queue has shut down and accepts no more work,
/// work runs on the calling thread, while <see cref="CheckAccess"/> still returns
/// <see langword="false"/> off the UI thread. Unit tests use <see cref="InlineUiDispatcher"/>.
/// </para>
/// <para>
/// Unlike <c>DispatcherQueueExtensions.InvokeIfRequired</c>, <see cref="Invoke"/> waits for the
/// work, as on WPF and Avalonia. Priorities map to <see cref="DispatcherQueuePriority.Low"/>,
/// <see cref="DispatcherQueuePriority.Normal"/> and <see cref="DispatcherQueuePriority.High"/>. See
/// <see cref="IUiDispatcher"/> for the rules all implementations follow.
/// </para>
/// </remarks>
public sealed class WinUiDispatcher : IUiDispatcher
{
    private const int Queued = 0;
    private const int Started = 1;
    private const int Cancelled = 2;

    private readonly DispatcherQueue dispatcherQueue;
    private readonly InlineUiDispatcher inline;

    /// <summary>
    /// Initializes a new instance of the <see cref="WinUiDispatcher"/> class that uses the queue of
    /// the current thread, which must be the UI thread.
    /// </summary>
    /// <param name="errorHandler">Receives the exceptions of work given to <c>Post</c>.</param>
    /// <exception cref="InvalidOperationException">The current thread has no dispatcher queue.</exception>
    public WinUiDispatcher(IErrorHandler? errorHandler = null)
        : this(GetQueueOfCurrentThread(), errorHandler)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WinUiDispatcher"/> class that uses the given
    /// queue.
    /// </summary>
    /// <param name="dispatcherQueue">The UI thread's dispatcher queue.</param>
    /// <param name="errorHandler">Receives the exceptions of work given to <c>Post</c>.</param>
    public WinUiDispatcher(
        DispatcherQueue dispatcherQueue,
        IErrorHandler? errorHandler = null)
    {
        ArgumentNullException.ThrowIfNull(dispatcherQueue);

        this.dispatcherQueue = dispatcherQueue;
        inline = new InlineUiDispatcher(errorHandler);
    }

    /// <inheritdoc />
    public bool CheckAccess()
        => dispatcherQueue.HasThreadAccess;

    /// <inheritdoc />
    public void Invoke(
        Action action,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (dispatcherQueue.HasThreadAccess)
        {
            inline.Invoke(action);
            return;
        }

        InvokeAsync(action, priority, CancellationToken.None)
            .GetAwaiter()
            .GetResult();
    }

    /// <inheritdoc />
    public T Invoke<T>(
        Func<T> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(func);

        return dispatcherQueue.HasThreadAccess
            ? inline.Invoke(func)
            : InvokeAsync(func, priority, CancellationToken.None)
                .GetAwaiter()
                .GetResult();
    }

    /// <inheritdoc />
    public Task InvokeAsync(
        Action action,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        return dispatcherQueue.HasThreadAccess || cancellationToken.IsCancellationRequested
            ? inline.InvokeAsync(action, priority, cancellationToken)
            : EnqueueAsync(
                () => AsCompletedAsync(inline.InvokeAsync(action, cancellationToken: CancellationToken.None)),
                priority,
                cancellationToken);
    }

    /// <inheritdoc />
    public Task<T> InvokeAsync<T>(
        Func<T> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(func);

        return dispatcherQueue.HasThreadAccess || cancellationToken.IsCancellationRequested
            ? inline.InvokeAsync(func, priority, cancellationToken)
            : EnqueueAsync(
                () => inline.InvokeAsync(func, cancellationToken: CancellationToken.None),
                priority,
                cancellationToken);
    }

    /// <inheritdoc />
    public Task InvokeAsync(
        Func<Task> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(func);

        return dispatcherQueue.HasThreadAccess || cancellationToken.IsCancellationRequested
            ? inline.InvokeAsync(func, priority, cancellationToken)
            : EnqueueAsync(
                () => AsCompletedAsync(inline.InvokeAsync(func, cancellationToken: CancellationToken.None)),
                priority,
                cancellationToken);
    }

    /// <inheritdoc />
    public Task<T> InvokeAsync<T>(
        Func<Task<T>> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(func);

        return dispatcherQueue.HasThreadAccess || cancellationToken.IsCancellationRequested
            ? inline.InvokeAsync(func, priority, cancellationToken)
            : EnqueueAsync(
                () => inline.InvokeAsync(func, cancellationToken: CancellationToken.None),
                priority,
                cancellationToken);
    }

    /// <inheritdoc />
    public void Post(
        Action action,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(action);

        // Queued even on the UI thread. The inline dispatcher reports an exception to the error
        // handler, or rethrows it on the UI thread, to the app's unhandled-exception handling.
        if (!dispatcherQueue.TryEnqueue(ToDispatcherQueuePriority(priority), () => inline.Post(action)))
        {
            inline.Post(action);
        }
    }

    /// <inheritdoc />
    public void Post(
        Func<Task> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(func);

        if (!dispatcherQueue.TryEnqueue(ToDispatcherQueuePriority(priority), () => inline.Post(func)))
        {
            inline.Post(func);
        }
    }

    private static DispatcherQueue GetQueueOfCurrentThread()
        => DispatcherQueue.GetForCurrentThread()
           ?? throw new InvalidOperationException(
               "The current thread has no DispatcherQueue. Create the WinUiDispatcher on the UI thread, or pass the UI thread's DispatcherQueue.");

    private static DispatcherQueuePriority ToDispatcherQueuePriority(
        UiDispatcherPriority priority)
        => priority switch
        {
            UiDispatcherPriority.Low => DispatcherQueuePriority.Low,
            UiDispatcherPriority.High => DispatcherQueuePriority.High,
            _ => DispatcherQueuePriority.Normal,
        };

    private static async Task<bool> AsCompletedAsync(Task task)
    {
        await task.ConfigureAwait(false);
        return true;
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "The exception is passed on through the returned task.")]
    private static async Task CompleteFromAsync<T>(
        TaskCompletionSource<T> completion,
        Func<Task<T>> work)
    {
        try
        {
            completion.TrySetResult(await work().ConfigureAwait(false));
        }
        catch (OperationCanceledException ex)
        {
            completion.TrySetCanceled(ex.CancellationToken);
        }
        catch (Exception ex)
        {
            completion.TrySetException(ex);
        }
    }

    /// <summary>
    /// Queues the work; its task completes when the work completed. A token cancelled before the
    /// work started cancels the task and the work does not run. When the queue accepts no more work
    /// (it has shut down), the work runs on the calling thread.
    /// </summary>
    private Task<T> EnqueueAsync<T>(
        Func<Task<T>> work,
        UiDispatcherPriority priority,
        CancellationToken cancellationToken)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var state = Queued;

        var registration = cancellationToken.Register(() =>
        {
            if (Interlocked.CompareExchange(ref state, Cancelled, Queued) == Queued)
            {
                completion.TrySetCanceled(cancellationToken);
            }
        });

        var enqueued = dispatcherQueue.TryEnqueue(
            ToDispatcherQueuePriority(priority),
            () =>
            {
                if (Interlocked.CompareExchange(ref state, Started, Queued) != Queued)
                {
                    return;
                }

                _ = registration.Unregister();
                _ = CompleteFromAsync(completion, work);
            });

        if (!enqueued &&
            Interlocked.CompareExchange(ref state, Started, Queued) == Queued)
        {
            _ = registration.Unregister();
            _ = CompleteFromAsync(completion, work);
        }

        return completion.Task;
    }
}