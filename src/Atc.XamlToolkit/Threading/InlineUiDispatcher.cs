namespace Atc.XamlToolkit.Threading;

/// <summary>
/// An <see cref="IUiDispatcher"/> that runs all work on the calling thread: for unit tests, and for
/// code that runs without a UI. The platform dispatchers use it on the UI thread and without a UI.
/// </summary>
/// <remarks>
/// <para>
/// <c>Invoke</c>, <c>InvokeAsync</c> and <c>Post</c> run the work before they return; the priority
/// is ignored. A cancelled token still cancels <c>InvokeAsync</c> before the work runs, and the task
/// of <c>InvokeAsync</c> carries the work's exception, as with a real UI.
/// </para>
/// <para>
/// <c>Post</c> reports an exception to the <see cref="IErrorHandler"/> given to the constructor.
/// Without one, an exception before the work's first <c>await</c> is thrown to the caller, and one
/// after it is raised on the caller's <see cref="SynchronizationContext"/>, if it has one (the UI
/// thread's unhandled-exception handling), like an <c>async void</c> method.
/// </para>
/// </remarks>
public sealed class InlineUiDispatcher : IUiDispatcher
{
    private readonly IErrorHandler? errorHandler;

    /// <summary>
    /// Initializes a new instance of the <see cref="InlineUiDispatcher"/> class.
    /// </summary>
    /// <param name="errorHandler">Receives the exceptions of work given to <c>Post</c>.</param>
    public InlineUiDispatcher(IErrorHandler? errorHandler = null)
    {
        this.errorHandler = errorHandler;
    }

    /// <inheritdoc />
    public bool CheckAccess()
        => true;

    /// <inheritdoc />
    public void Invoke(
        Action action,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(action);

        action();
    }

    /// <inheritdoc />
    public T Invoke<T>(
        Func<T> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(func);

        return func();
    }

    /// <inheritdoc />
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "The exception is passed on through the returned task.")]
    public Task InvokeAsync(
        Action action,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled(cancellationToken);
        }

        try
        {
            action();
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            return Task.FromException(ex);
        }
    }

    /// <inheritdoc />
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "The exception is passed on through the returned task.")]
    public Task<T> InvokeAsync<T>(
        Func<T> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(func);

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<T>(cancellationToken);
        }

        try
        {
            return Task.FromResult(func());
        }
        catch (Exception ex)
        {
            return Task.FromException<T>(ex);
        }
    }

    /// <inheritdoc />
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "The exception is passed on through the returned task.")]
    public Task InvokeAsync(
        Func<Task> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(func);

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled(cancellationToken);
        }

        try
        {
            return func() ?? Task.FromException(NoTaskException());
        }
        catch (Exception ex)
        {
            return Task.FromException(ex);
        }
    }

    /// <inheritdoc />
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "The exception is passed on through the returned task.")]
    public Task<T> InvokeAsync<T>(
        Func<Task<T>> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(func);

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<T>(cancellationToken);
        }

        try
        {
            return func() ?? Task.FromException<T>(NoTaskException());
        }
        catch (Exception ex)
        {
            return Task.FromException<T>(ex);
        }
    }

    /// <inheritdoc />
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "The exception is reported to the error handler.")]
    public void Post(
        Action action,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(action);

        try
        {
            action();
        }
        catch (Exception ex) when (errorHandler is not null)
        {
            errorHandler.HandleError(ex);
        }
    }

    /// <inheritdoc />
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "The exception is reported to the error handler.")]
    public void Post(
        Func<Task> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(func);

        Task? task;

        try
        {
            task = func();
        }
        catch (Exception ex) when (errorHandler is not null)
        {
            errorHandler.HandleError(ex);
            return;
        }

        if (task is null || task.IsCompletedSuccessfully || task.IsCanceled)
        {
            return;
        }

        if (task.IsFaulted)
        {
            if (errorHandler is null)
            {
                // Throws the work's exception to the caller.
                task.GetAwaiter().GetResult();
                return;
            }

            errorHandler.HandleError(GetException(task));
            return;
        }

        ReportWhenFaulted(task, SynchronizationContext.Current);
    }

    private void ReportWhenFaulted(
        Task task,
        SynchronizationContext? context)
    {
        if (errorHandler is null && context is null)
        {
            // Nowhere to report it: like a fire-and-forget task, it stays on the task.
            return;
        }

        _ = task.ContinueWith(
            faulted =>
            {
                var exception = GetException(faulted);

                if (errorHandler is not null)
                {
                    errorHandler.HandleError(exception);
                }
                else
                {
                    var dispatchInfo = ExceptionDispatchInfo.Capture(exception);
                    context!.Post(static state => ((ExceptionDispatchInfo)state!).Throw(), dispatchInfo);
                }
            },
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    private static Exception GetException(Task faulted)
        => faulted.Exception!.InnerExceptions.Count == 1
            ? faulted.Exception.InnerExceptions[0]
            : faulted.Exception;

    private static InvalidOperationException NoTaskException()
        => new("The function returned no task.");
}