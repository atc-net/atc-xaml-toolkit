namespace Atc.XamlToolkit.Threading;

/// <summary>
/// The WPF <see cref="IUiDispatcher"/>: runs work on the application's UI thread through its
/// <see cref="Dispatcher"/>.
/// </summary>
/// <remarks>
/// <para>
/// Without a dispatcher argument it uses <c>Application.Current.Dispatcher</c>, read at each call.
/// Without an <see cref="Application"/> (unit tests), or once the dispatcher has started to shut
/// down, work runs on the calling thread. Pass a <see cref="Dispatcher"/> for WPF hosted without an
/// <see cref="Application"/>, for example in an <c>ElementHost</c> or an add-in.
/// </para>
/// <para>
/// Priorities map to <see cref="DispatcherPriority.Background"/>, <see cref="DispatcherPriority.Normal"/>
/// and <see cref="DispatcherPriority.Send"/>. See <see cref="IUiDispatcher"/> for the rules all
/// implementations follow.
/// </para>
/// </remarks>
public sealed class WpfUiDispatcher : IUiDispatcher
{
    private readonly Dispatcher? dispatcher;
    private readonly InlineUiDispatcher inline;

    /// <summary>
    /// Initializes a new instance of the <see cref="WpfUiDispatcher"/> class that uses
    /// <c>Application.Current.Dispatcher</c>.
    /// </summary>
    /// <param name="errorHandler">Receives the exceptions of work given to <c>Post</c>.</param>
    public WpfUiDispatcher(IErrorHandler? errorHandler = null)
    {
        inline = new InlineUiDispatcher(errorHandler);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WpfUiDispatcher"/> class that uses the given
    /// dispatcher.
    /// </summary>
    /// <param name="dispatcher">The UI thread's dispatcher.</param>
    /// <param name="errorHandler">Receives the exceptions of work given to <c>Post</c>.</param>
    public WpfUiDispatcher(
        Dispatcher dispatcher,
        IErrorHandler? errorHandler = null)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);

        this.dispatcher = dispatcher;
        inline = new InlineUiDispatcher(errorHandler);
    }

    /// <inheritdoc />
    public bool CheckAccess()
        => GetUiDispatcher() is not { } ui || ui.CheckAccess();

    /// <inheritdoc />
    public void Invoke(
        Action action,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (GetDispatcherToQueueOn() is not { } ui)
        {
            inline.Invoke(action);
            return;
        }

        var operation = ui.InvokeAsync(action, ToDispatcherPriority(priority));

        try
        {
            operation.Wait();
        }
        catch (OperationCanceledException) when (operation.Status == DispatcherOperationStatus.Aborted)
        {
            // The dispatcher shut down before the work ran.
            inline.Invoke(action);
            return;
        }

        operation.Task.GetAwaiter().GetResult();
    }

    /// <inheritdoc />
    public T Invoke<T>(
        Func<T> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(func);

        if (GetDispatcherToQueueOn() is not { } ui)
        {
            return inline.Invoke(func);
        }

        var operation = ui.InvokeAsync(func, ToDispatcherPriority(priority));

        try
        {
            operation.Wait();
        }
        catch (OperationCanceledException) when (operation.Status == DispatcherOperationStatus.Aborted)
        {
            // The dispatcher shut down before the work ran.
            return inline.Invoke(func);
        }

        return operation.Task.GetAwaiter().GetResult();
    }

    /// <inheritdoc />
    public Task InvokeAsync(
        Action action,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (GetDispatcherToQueueOn() is not { } ui || cancellationToken.IsCancellationRequested)
        {
            return inline.InvokeAsync(action, priority, cancellationToken);
        }

        var operation = ui.InvokeAsync(action, ToDispatcherPriority(priority), cancellationToken);

        return WhenRunAsync(
            operation,
            operation.Task,
            () => inline.InvokeAsync(action, cancellationToken: CancellationToken.None),
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<T> InvokeAsync<T>(
        Func<T> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(func);

        if (GetDispatcherToQueueOn() is not { } ui || cancellationToken.IsCancellationRequested)
        {
            return inline.InvokeAsync(func, priority, cancellationToken);
        }

        var operation = ui.InvokeAsync(func, ToDispatcherPriority(priority), cancellationToken);

        return WhenRunAsync(
            operation,
            operation.Task,
            () => inline.InvokeAsync(func, cancellationToken: CancellationToken.None),
            cancellationToken);
    }

    /// <inheritdoc />
    public Task InvokeAsync(
        Func<Task> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(func);

        if (GetDispatcherToQueueOn() is not { } ui || cancellationToken.IsCancellationRequested)
        {
            return inline.InvokeAsync(func, priority, cancellationToken);
        }

        // The inline dispatcher turns an exception or a missing task into a faulted task.
        var operation = ui.InvokeAsync(() => inline.InvokeAsync(func, cancellationToken: CancellationToken.None), ToDispatcherPriority(priority), cancellationToken);

        return WhenRunAsync(
                operation,
                operation.Task,
                () => Task.FromResult(inline.InvokeAsync(func, cancellationToken: CancellationToken.None)),
                cancellationToken)
            .Unwrap();
    }

    /// <inheritdoc />
    public Task<T> InvokeAsync<T>(
        Func<Task<T>> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(func);

        if (GetDispatcherToQueueOn() is not { } ui || cancellationToken.IsCancellationRequested)
        {
            return inline.InvokeAsync(func, priority, cancellationToken);
        }

        var operation = ui.InvokeAsync(() => inline.InvokeAsync(func, cancellationToken: CancellationToken.None), ToDispatcherPriority(priority), cancellationToken);

        return WhenRunAsync(
                operation,
                operation.Task,
                () => Task.FromResult(inline.InvokeAsync(func, cancellationToken: CancellationToken.None)),
                cancellationToken)
            .Unwrap();
    }

    /// <inheritdoc />
    public void Post(
        Action action,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (GetUiDispatcher() is not { } ui)
        {
            inline.Post(action);
            return;
        }

        // Queued even on the UI thread. The inline dispatcher reports an exception to the error
        // handler, or rethrows it here, on the UI thread, to the dispatcher's unhandled-exception
        // handling.
        _ = ui.BeginInvoke(ToDispatcherPriority(priority), new Action(() => inline.Post(action)));
    }

    /// <inheritdoc />
    public void Post(
        Func<Task> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal)
    {
        ArgumentNullException.ThrowIfNull(func);

        if (GetUiDispatcher() is not { } ui)
        {
            inline.Post(func);
            return;
        }

        _ = ui.BeginInvoke(ToDispatcherPriority(priority), new Action(() => inline.Post(func)));
    }

    private static DispatcherPriority ToDispatcherPriority(
        UiDispatcherPriority priority)
        => priority switch
        {
            UiDispatcherPriority.Low => DispatcherPriority.Background,
            UiDispatcherPriority.High => DispatcherPriority.Send,
            _ => DispatcherPriority.Normal,
        };

    /// <summary>
    /// The task of the queued work; when the dispatcher shut down before the work ran (the
    /// operation is aborted, not cancelled by the caller), the work runs inline instead.
    /// </summary>
    private static async Task WhenRunAsync(
        DispatcherOperation operation,
        Task queued,
        Func<Task> runInline,
        CancellationToken cancellationToken)
    {
        try
        {
            await queued.ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (IsAbortedByShutdown(operation, cancellationToken))
        {
            await runInline().ConfigureAwait(false);
        }
    }

    private static async Task<T> WhenRunAsync<T>(
        DispatcherOperation operation,
        Task<T> queued,
        Func<Task<T>> runInline,
        CancellationToken cancellationToken)
    {
        try
        {
            return await queued.ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (IsAbortedByShutdown(operation, cancellationToken))
        {
            return await runInline().ConfigureAwait(false);
        }
    }

    private static bool IsAbortedByShutdown(
        DispatcherOperation operation,
        CancellationToken cancellationToken)
        => operation.Status == DispatcherOperationStatus.Aborted &&
           !cancellationToken.IsCancellationRequested;

    private Dispatcher? GetUiDispatcher()
    {
        var ui = dispatcher ?? Application.Current?.Dispatcher;

        return ui is null || ui.HasShutdownStarted
            ? null
            : ui;
    }

    /// <summary>
    /// The dispatcher to queue work on, or null when the work runs inline: on the UI thread, or
    /// without a UI.
    /// </summary>
    private Dispatcher? GetDispatcherToQueueOn()
        => GetUiDispatcher() is { } ui && !ui.CheckAccess()
            ? ui
            : null;
}