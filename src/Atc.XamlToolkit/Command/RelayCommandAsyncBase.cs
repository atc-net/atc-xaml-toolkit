// ReSharper disable AsyncVoidMethod
// ReSharper disable InvertIf
namespace Atc.XamlToolkit.Command;

/// <summary>
/// Base class for asynchronous relay commands that provides common functionality for async command execution logic.
/// </summary>
public abstract class RelayCommandAsyncBase : IRelayCommandAsync, INotifyPropertyChanged
{
    private readonly Func<Task>? execute;
    private readonly Func<CancellationToken, Task>? executeWithCancellation;
    private readonly WeakFunc<bool>? wfCanExecute;
    private readonly IErrorHandler? errorHandler;
    private readonly AsyncRunTokenSources runTokenSources = new();
    private readonly AsyncExecutionCount executionCount = new();
    private bool isExecuting;
    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed", Justification = "Disposed in Dispose unless a run in progress owns it; that run disposes it when it ends.")]
    private CancellationTokenSource? cancellationTokenSource;
    private IRelayCommand? cancelCommand;

    /// <summary>
    /// Gets a value indicating whether the command is currently executing.
    /// </summary>
    public bool IsExecuting => isExecuting;

    /// <inheritdoc />
    public bool CanBeCanceled => runTokenSources.CanBeCanceled;

    /// <inheritdoc />
    public bool IsCancellationRequested
        => runTokenSources.IsCancellationRequested;

    /// <inheritdoc />
    public IRelayCommand CancelCommand
        => LazyInitializer.EnsureInitialized(ref cancelCommand, CreateCancelCommand);

    /// <summary>
    /// Initializes a new instance of the <see cref="RelayCommandAsyncBase"/> class.
    /// </summary>
    /// <param name="execute">
    /// The execution logic.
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
    protected RelayCommandAsyncBase(
        Func<Task> execute,
        Func<bool>? canExecute = null,
        IErrorHandler? errorHandler = null,
        bool keepTargetAlive = false)
    {
        this.execute = execute ?? throw new ArgumentNullException(nameof(execute));

        if (canExecute is not null)
        {
            wfCanExecute = new WeakFunc<bool>(canExecute, keepTargetAlive);
        }

        this.errorHandler = errorHandler;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RelayCommandAsyncBase"/> class with cancellation support.
    /// </summary>
    /// <param name="execute">
    /// The execution logic with cancellation token support.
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
    protected RelayCommandAsyncBase(
        Func<CancellationToken, Task> execute,
        Func<bool>? canExecute = null,
        IErrorHandler? errorHandler = null,
        bool keepTargetAlive = false)
    {
        executeWithCancellation = execute ?? throw new ArgumentNullException(nameof(execute));

        if (canExecute is not null)
        {
            wfCanExecute = new WeakFunc<bool>(canExecute, keepTargetAlive);
        }

        this.errorHandler = errorHandler;
    }

    /// <summary>
    /// Occurs when changes occur that affect whether the command should execute.
    /// </summary>
    public abstract event EventHandler? CanExecuteChanged;

    /// <summary>
    /// Occurs when a property value changes.
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <inheritdoc />
    public abstract void RaiseCanExecuteChanged();

    /// <summary>
    /// Raises the PropertyChanged event.
    /// </summary>
    /// <param name="propertyName">The name of the property that changed.</param>
    protected virtual void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        var handler = PropertyChanged;
        if (handler is null)
        {
            return;
        }

        handler(this, Mvvm.PropertyChangedEventArgsCache.Get(propertyName));
    }

    /// <summary>
    /// Creates the command that <see cref="CancelCommand"/> returns: a command of the platform that calls
    /// <see cref="Cancel"/> and can execute while <see cref="CanBeCanceled"/> is true. The command raises its
    /// <see cref="ICommand.CanExecuteChanged"/> when <see cref="CanBeCanceled"/> may have changed.
    /// </summary>
    /// <returns>The cancel command.</returns>
    protected abstract IRelayCommand CreateCancelCommand();

    /// <summary>
    /// Cancels every run in progress, through the <see cref="CancellationToken"/> passed to a delegate that takes
    /// one. A delegate without a token is not stopped: it runs to its end.
    /// </summary>
    public virtual void Cancel()
    {
        if (runTokenSources.CancelAll())
        {
            RaiseCancellationStateChanged();
        }
    }

    /// <inheritdoc />
    public bool CanExecute(object? parameter)
    {
        // Cannot execute if already executing
        if (isExecuting)
        {
            return false;
        }

        return wfCanExecute is null ||
               ((wfCanExecute.IsStatic || wfCanExecute.IsAlive) && wfCanExecute.Execute());
    }

    /// <inheritdoc />
    [SuppressMessage("AsyncUsage", "AsyncFixer03:Fire-and-forget async-void methods or delegates", Justification = "OK - ICommand signature")]
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "OK - errorHandler will handle it")]
    public async void Execute(object? parameter)
    {
        if (isExecuting || !CanExecute(parameter))
        {
            return;
        }

        try
        {
            await ExecuteAsync(parameter).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            // Cancellation is expected and not an error - just complete silently
        }
        catch (Exception ex) when ((errorHandler ?? CommandErrorHandler.Default) is { } handler)
        {
            handler.HandleError(ex);
        }
    }

    /// <summary>
    /// Executes the command asynchronously. The execution state (<see cref="IsExecuting"/>,
    /// <see cref="CanExecuteChanged"/> and the cancellation token) is managed the same way
    /// as for <see cref="Execute"/>, but exceptions are propagated to the caller.
    /// </summary>
    /// <param name="parameter">The command parameter (ignored in this implementation).</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    public async Task ExecuteAsync(object? parameter)
    {
        if (execute is null && executeWithCancellation is null)
        {
            return;
        }

        // Every run gets its own token source; Cancel() cancels all runs that are in progress.
        var runTokenSource = executeWithCancellation is not null
            ? runTokenSources.Start(ref cancellationTokenSource)
            : null;

        try
        {
            // Inside the try: when an IsExecuting or CanExecuteChanged handler throws as the run
            // starts, the finally still ends the run, so the command does not stay executing.
            BeginExecution();

            if (runTokenSource is not null)
            {
                RaiseCancellationStateChanged();
                await executeWithCancellation!(runTokenSource.Token).ConfigureAwait(true);
            }
            else
            {
                await execute!().ConfigureAwait(true);
            }
        }
        finally
        {
            if (runTokenSource is not null)
            {
                runTokenSources.Finish(runTokenSource, ref cancellationTokenSource);
            }

            // After EndExecution: a handler that throws here cannot leave the command executing.
            EndExecution();

            if (runTokenSource is not null)
            {
                RaiseCancellationStateChanged();
            }
        }
    }

    /// <summary>
    /// Releases the unmanaged resources used by the <see cref="RelayCommandAsyncBase"/> and optionally releases the managed resources.
    /// </summary>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Releases the unmanaged resources used by the <see cref="RelayCommandAsyncBase"/> and optionally releases the managed resources.
    /// </summary>
    /// <param name="disposing">true to release both managed and unmanaged resources; false to release only unmanaged resources.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        runTokenSources.DisposeLatest(ref cancellationTokenSource);
    }

    private void BeginExecution()
    {
        if (!executionCount.Begin(ref isExecuting))
        {
            return;
        }

        OnPropertyChanged(nameof(IsExecuting));
        RaiseCanExecuteChanged();
    }

    private void EndExecution()
    {
        if (!executionCount.End(ref isExecuting))
        {
            return;
        }

        OnPropertyChanged(nameof(IsExecuting));
        RaiseCanExecuteChanged();
    }

    private void RaiseCancellationStateChanged()
    {
        OnPropertyChanged(nameof(CanBeCanceled));
        OnPropertyChanged(nameof(IsCancellationRequested));
        Volatile.Read(ref cancelCommand)?.RaiseCanExecuteChanged();
    }
}