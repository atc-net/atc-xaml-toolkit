namespace Atc.XamlToolkit.Threading;

/// <summary>
/// The Avalonia <see cref="IUiDispatcher"/>: runs work on the UI thread through its
/// <see cref="Dispatcher"/>.
/// </summary>
/// <remarks>
/// <para>
/// Without a dispatcher argument it uses <see cref="Dispatcher.UIThread"/> once the
/// <see cref="Application"/> exists; before that (unit tests without the headless platform), work
/// runs on the calling thread. Once the dispatcher has started to shut down, work runs on the
/// calling thread as well.
/// </para>
/// <para>
/// Priorities map to <see cref="DispatcherPriority.Background"/>, <see cref="DispatcherPriority.Normal"/>
/// and <see cref="DispatcherPriority.Send"/>. See <see cref="IUiDispatcher"/> for the rules all
/// implementations follow.
/// </para>
/// </remarks>
public sealed class AvaloniaUiDispatcher : IUiDispatcher
{
    /// <summary>
    /// Avalonia's HasShutdownStarted is internal: shutdown is tracked through ShutdownStarted and
    /// ShutdownFinished, with one subscription per dispatcher however many AvaloniaUiDispatcher
    /// instances use it.
    /// </summary>
    private static readonly ConditionalWeakTable<Dispatcher, ShutdownFlag> ShutdownFlags = new();
    private static readonly Lock ShutdownFlagsLock = new();

    private readonly Dispatcher? dispatcher;
    private readonly InlineUiDispatcher inline;

    /// <summary>
    /// Initializes a new instance of the <see cref="AvaloniaUiDispatcher"/> class that uses
    /// <see cref="Dispatcher.UIThread"/>.
    /// </summary>
    /// <param name="errorHandler">Receives the exceptions of work given to <c>Post</c>.</param>
    public AvaloniaUiDispatcher(IErrorHandler? errorHandler = null)
    {
        inline = new InlineUiDispatcher(errorHandler);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AvaloniaUiDispatcher"/> class that uses the given
    /// dispatcher.
    /// </summary>
    /// <param name="dispatcher">The UI thread's dispatcher.</param>
    /// <param name="errorHandler">Receives the exceptions of work given to <c>Post</c>.</param>
    public AvaloniaUiDispatcher(
        Dispatcher dispatcher,
        IErrorHandler? errorHandler = null)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);

        this.dispatcher = dispatcher;
        inline = new InlineUiDispatcher(errorHandler);
        _ = GetShutdownFlag(dispatcher);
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

        operation.GetTask().GetAwaiter().GetResult();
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

        return operation.GetTask().GetAwaiter().GetResult();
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
            operation.GetTask(),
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
            operation.GetTask(),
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
                operation.GetTask(),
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
                operation.GetTask(),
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
        ui.Post(() => inline.Post(action), ToDispatcherPriority(priority));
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

        ui.Post(() => inline.Post(func), ToDispatcherPriority(priority));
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

    private static ShutdownFlag GetShutdownFlag(Dispatcher dispatcher)
    {
        if (ShutdownFlags.TryGetValue(dispatcher, out var flag))
        {
            return flag;
        }

        // GetValue may call the factory on two threads at once; the lock makes it subscribe once.
        lock (ShutdownFlagsLock)
        {
            return ShutdownFlags.GetValue(dispatcher, CreateShutdownFlag);
        }
    }

    private static ShutdownFlag CreateShutdownFlag(Dispatcher dispatcher)
    {
        var flag = new ShutdownFlag();

        // ShutdownFinished also catches a shutdown that had started before this subscription.
        dispatcher.ShutdownStarted += (_, _) => flag.HasStarted = true;
        dispatcher.ShutdownFinished += (_, _) => flag.HasStarted = true;

        // A dispatcher that has shut down aborts new work straight away; one that has not gets a
        // no-op queued, which is aborted again here.
        var probe = dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
        if (probe.Status == DispatcherOperationStatus.Aborted)
        {
            flag.HasStarted = true;
        }
        else
        {
            probe.Abort();
        }

        return flag;
    }

    private Dispatcher? GetUiDispatcher()
    {
        // Dispatcher.UIThread is not read before the Application exists: read on another thread
        // first, it would make that thread the UI thread.
        var ui = dispatcher ?? (Application.Current is null ? null : Dispatcher.UIThread);

        return ui is null || GetShutdownFlag(ui).HasStarted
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

    private sealed class ShutdownFlag
    {
        private volatile bool hasStarted;

        public bool HasStarted
        {
            get => hasStarted;
            set => hasStarted = value;
        }
    }
}