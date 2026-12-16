// ReSharper disable AsyncVoidMethod
namespace Atc.XamlToolkit.Command;

/// <summary>
/// A generic asynchronous command whose sole purpose is to relay its functionality to other
/// objects by invoking delegates. The default return value for the CanExecute method is 'true'.
/// This class allows you to accept command parameters in the Execute and CanExecute callback methods.
/// </summary>
/// <typeparam name="T">The type of the command parameter.</typeparam>
/// <remarks>
/// See <see cref="RelayCommandAsync"/> for the WinUI-specific threading notes — they apply to this
/// generic variant identically. In short: construct on the UI thread, and <c>PropertyChanged</c>
/// for <c>IsExecuting</c>, <c>CanBeCanceled</c> and <c>IsCancellationRequested</c> is auto-marshalled
/// via the captured <see cref="DispatcherQueue"/> so that
/// <c>x:Bind</c> against <c>IsExecuting</c> works from background-thread completions without
/// <c>RPC_E_WRONG_THREAD</c>.
/// </remarks>
public class RelayCommandAsync<T> : RelayCommandAsyncBase<T>
{
    private readonly CanExecuteChangedEvent canExecuteChanged = new();
    private readonly DispatcherQueue? dispatcherQueue;

    /// <summary>
    /// Initializes a new instance of the <see cref="RelayCommandAsync{T}"/> class that can always execute.
    /// </summary>
    /// <param name="execute">
    /// The asynchronous execution logic.
    /// </param>
    /// <param name="canExecute">
    /// The execution status logic.
    /// </param>
    /// <param name="errorHandler">
    /// The error handler used to process exceptions that occur during command execution.
    /// </param>
    /// <param name="keepTargetAlive">
    /// If true, the command holds its delegates' targets strongly, which keeps an object whose method one of
    /// them is alive. A lambda that captures variables does not need it: the command keeps its closure alive anyway.
    /// </param>
    /// <exception cref="ArgumentNullException">If the execute argument is null.</exception>
    public RelayCommandAsync(
        Func<T, Task> execute,
        Func<T, bool>? canExecute = null,
        IErrorHandler? errorHandler = null,
        bool keepTargetAlive = false)
        : base(
            execute,
            canExecute,
            errorHandler,
            keepTargetAlive)
    {
        try
        {
            dispatcherQueue = DispatcherQueue.GetForCurrentThread();
        }
        catch (COMException)
        {
            // In test environments or without WinUI runtime, this may fail - that's OK
            // The PropertyChanged marshalling will handle null dispatcher gracefully
        }
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RelayCommandAsync{T}"/> class with cancellation support.
    /// </summary>
    /// <param name="execute">
    /// The asynchronous execution logic with cancellation token support.
    /// </param>
    /// <param name="canExecute">
    /// The execution status logic.
    /// </param>
    /// <param name="errorHandler">
    /// The error handler used to process exceptions that occur during command execution.
    /// </param>
    /// <param name="keepTargetAlive">
    /// If true, the command holds its delegates' targets strongly, which keeps an object whose method one of
    /// them is alive. A lambda that captures variables does not need it: the command keeps its closure alive anyway.
    /// </param>
    /// <exception cref="ArgumentNullException">If the execute argument is null.</exception>
    public RelayCommandAsync(
        Func<T, CancellationToken, Task> execute,
        Func<T, bool>? canExecute = null,
        IErrorHandler? errorHandler = null,
        bool keepTargetAlive = false)
        : base(
            execute,
            canExecute,
            errorHandler,
            keepTargetAlive)
    {
        try
        {
            dispatcherQueue = DispatcherQueue.GetForCurrentThread();
        }
        catch (COMException)
        {
            // In test environments or without WinUI runtime, this may fail - that's OK
            // The PropertyChanged marshalling will handle null dispatcher gracefully
        }
    }

    /// <summary>
    /// Occurs when changes occur that affect whether the command should execute.
    /// </summary>
    public override event EventHandler? CanExecuteChanged
    {
        add => canExecuteChanged.Add(value);
        remove => canExecuteChanged.Remove(value);
    }

    /// <summary>
    /// Raises the <see cref="CanExecuteChanged"/> event.
    /// </summary>
    public override void RaiseCanExecuteChanged()
    {
        canExecuteChanged.Raise(this);
    }

    /// <inheritdoc />
    protected override IRelayCommand CreateCancelCommand()
        => new RelayCommand(Cancel, () => CanBeCanceled, keepTargetAlive: true);

    /// <inheritdoc />
    protected override void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        // Always marshal PropertyChanged to UI thread for WinUI x:Bind compatibility
        DispatcherQueue? queue = null;

        try
        {
            queue = DispatcherQueue.GetForCurrentThread() ?? dispatcherQueue;
        }
        catch (COMException)
        {
            // In test environments, GetForCurrentThread may fail
            queue = dispatcherQueue;
        }

        if (queue is not null && !queue.HasThreadAccess)
        {
            // We're on a background thread, marshal to UI thread asynchronously
            _ = queue.TryEnqueue(DispatcherQueuePriority.High, () =>
            {
                base.OnPropertyChanged(propertyName);
            });
        }
        else
        {
            // Already on UI thread or no dispatcher available
            base.OnPropertyChanged(propertyName);
        }
    }
}