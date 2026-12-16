// ReSharper disable AsyncVoidMethod
// ReSharper disable InvertIf
namespace Atc.XamlToolkit.Command;

/// <summary>
/// Base class for generic asynchronous relay commands that provides common functionality for async command execution logic with typed parameters.
/// </summary>
/// <typeparam name="T">The type of the command parameter.</typeparam>
public abstract class RelayCommandAsyncBase<T> : IRelayCommandAsync<T>, INotifyPropertyChanged
{
    private readonly Func<T, Task>? execute;
    private readonly Func<T, CancellationToken, Task>? executeWithCancellation;
    private readonly WeakFunc<T, bool>? wfCanExecute;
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
    /// Initializes a new instance of the <see cref="RelayCommandAsyncBase{T}"/> class.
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
    protected RelayCommandAsyncBase(
        Func<T, Task> execute,
        Func<T, bool>? canExecute = null,
        IErrorHandler? errorHandler = null,
        bool keepTargetAlive = false)
    {
        this.execute = execute ?? throw new ArgumentNullException(nameof(execute));

        if (canExecute is not null)
        {
            wfCanExecute = new WeakFunc<T, bool>(canExecute, keepTargetAlive);
        }

        this.errorHandler = errorHandler;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RelayCommandAsyncBase{T}"/> class with cancellation support.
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
    protected RelayCommandAsyncBase(
        Func<T, CancellationToken, Task> execute,
        Func<T, bool>? canExecute = null,
        IErrorHandler? errorHandler = null,
        bool keepTargetAlive = false)
    {
        executeWithCancellation = execute ?? throw new ArgumentNullException(nameof(execute));

        if (canExecute is not null)
        {
            wfCanExecute = new WeakFunc<T, bool>(canExecute, keepTargetAlive);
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

        if (wfCanExecute is null)
        {
            return true;
        }

        if (!wfCanExecute.IsStatic && !wfCanExecute.IsAlive)
        {
            return false;
        }

        if (!CommandParameterConverter.TryConvert<T>(parameter, out var val))
        {
            return false;
        }

        return val switch
        {
            null when typeof(T).IsValueType => wfCanExecute.Execute(),
            null or T => wfCanExecute.Execute((T)val!),
            _ => false,
        };
    }

    /// <inheritdoc />
    /// <remarks>
    /// <para>
    /// <b>Null pass-through.</b> When <paramref name="parameter"/> is <see langword="null"/>
    /// and <typeparamref name="T"/> is a reference type, the async <c>execute</c> delegate
    /// is invoked with <see langword="null"/>. The .NET runtime cannot distinguish between
    /// <c>T</c> and <c>T?</c> at runtime (both resolve to the same <see cref="Type"/>), so
    /// the toolkit cannot conditionally skip execution based on declared nullability — guard
    /// the parameter inside your delegate if a null value is unsafe.
    /// </para>
    /// <para>
    /// When <typeparamref name="T"/> is a value type, a null parameter is replaced with
    /// <c>default(T)</c> before the delegate runs.
    /// </para>
    /// <para>
    /// Parameter conversion (<see cref="Convert.ChangeType(object?, Type)"/>) failures and
    /// exceptions thrown by the async body are routed to the registered
    /// <see cref="IErrorHandler"/>. <see cref="OperationCanceledException"/> is silently
    /// swallowed (cancellation is the success path). See
    /// <c>docs/Command/ErrorHandling.md</c> for the full contract.
    /// </para>
    /// </remarks>
    [SuppressMessage("AsyncUsage", "AsyncFixer03:Fire-and-forget async-void methods or delegates", Justification = "OK - ICommand signature")]
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "OK - errorHandler will handle it")]
    [SuppressMessage("Design", "MA0051:Method is too long", Justification = "OK.")]
    public async void Execute(object? parameter)
    {
        object? val;

        // Convert.ChangeType throws on overflow / format / unsupported casts.
        // Without this guard the throw escapes from async void and can crash
        // the process (no AppDomain handler for fire-and-forget continuations).
        try
        {
            val = CommandParameterConverter.Convert<T>(parameter);
        }
        catch (Exception ex) when ((errorHandler ?? CommandErrorHandler.Default) is { } handler)
        {
            handler.HandleError(ex);
            return;
        }
        catch (InvalidCastException)
        {
            return;
        }
        catch (FormatException)
        {
            return;
        }
        catch (OverflowException)
        {
            return;
        }

        // A parameter that is not (convertible to) T can never be passed to the delegate.
        if (val is not null and not T)
        {
            return;
        }

        if (isExecuting || !CanExecute(val))
        {
            return;
        }

        try
        {
            await ExecuteAsync(val is null ? default! : (T)val).ConfigureAwait(true);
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
    /// <param name="parameter">The command parameter.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    public async Task ExecuteAsync(T parameter)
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
                await executeWithCancellation!(parameter, runTokenSource.Token).ConfigureAwait(true);
            }
            else
            {
                await execute!(parameter).ConfigureAwait(true);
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
    /// Releases the unmanaged resources used by the <see cref="RelayCommandAsyncBase{T}"/> and optionally releases the managed resources.
    /// </summary>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Releases the unmanaged resources used by the <see cref="RelayCommandAsyncBase{T}"/> and optionally releases the managed resources.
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