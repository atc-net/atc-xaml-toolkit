namespace Atc.XamlToolkit.Command;

/// <summary>
/// A generic asynchronous command that relays its work to delegates, and works with WPF, WinUI and Avalonia
/// alike. The default return value for the CanExecute method is 'true', except while the command runs. This class
/// allows you to accept command parameters in the Execute and CanExecute callback methods.
/// </summary>
/// <typeparam name="T">The type of the command parameter.</typeparam>
/// <remarks>
/// <para>
/// It is for a library that references the core package and no platform package, such as view models shared by a
/// WPF and an Avalonia application: <c>[RelayCommand]</c> creates it there. A view binds to it through
/// <see cref="IRelayCommandAsync{T}"/> as to the <c>RelayCommandAsync&lt;T&gt;</c> of a platform package.
/// </para>
/// <para>
/// <see cref="CanExecuteChanged"/> is raised on the <see cref="SynchronizationContext"/> of the thread that
/// subscribed, so a control is updated on its own thread. Unlike the WPF <c>RelayCommandAsync&lt;T&gt;</c>, the
/// command is not asked again after input: call <see cref="RaiseCanExecuteChanged"/> when what the execution status
/// logic reads changes, or use <c>[NotifyCanExecuteChangedFor]</c>. The command raises it itself when it starts and
/// ends.
/// </para>
/// <para>
/// <c>PropertyChanged</c> for <c>IsExecuting</c> is raised on the thread the run starts and ends on, which is the
/// UI thread for a command started by a control.
/// </para>
/// </remarks>
public sealed class PortableRelayCommandAsync<T> : RelayCommandAsyncBase<T>
{
    private readonly PortableCanExecuteChangedEvent canExecuteChanged = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="PortableRelayCommandAsync{T}"/> class.
    /// </summary>
    /// <param name="execute">
    /// The asynchronous execution logic.
    /// </param>
    /// <param name="canExecute">
    /// The execution status logic.
    /// </param>
    /// <param name="errorHandler">
    /// The error handler used to process exceptions that occur during command execution;
    /// <see cref="CommandErrorHandler.Default"/> when null.
    /// </param>
    /// <param name="keepTargetAlive">
    /// If true, the command holds its delegates' targets strongly, which keeps an object whose method one of
    /// them is alive. A lambda that captures variables does not need it: the command keeps its closure alive anyway.
    /// </param>
    /// <exception cref="ArgumentNullException">If the execute argument is null.</exception>
    public PortableRelayCommandAsync(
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
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PortableRelayCommandAsync{T}"/> class with cancellation support.
    /// </summary>
    /// <param name="execute">
    /// The asynchronous execution logic with cancellation token support.
    /// </param>
    /// <param name="canExecute">
    /// The execution status logic.
    /// </param>
    /// <param name="errorHandler">
    /// The error handler used to process exceptions that occur during command execution;
    /// <see cref="CommandErrorHandler.Default"/> when null.
    /// </param>
    /// <param name="keepTargetAlive">
    /// If true, the command holds its delegates' targets strongly, which keeps an object whose method one of
    /// them is alive. A lambda that captures variables does not need it: the command keeps its closure alive anyway.
    /// </param>
    /// <exception cref="ArgumentNullException">If the execute argument is null.</exception>
    public PortableRelayCommandAsync(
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
    }

    /// <summary>
    /// Occurs when changes occur that affect whether the command should execute.
    /// </summary>
    public override event EventHandler? CanExecuteChanged
    {
        add => canExecuteChanged.Add(value);
        remove => canExecuteChanged.Remove(value);
    }

    /// <inheritdoc />
    public override void RaiseCanExecuteChanged()
        => canExecuteChanged.Raise(this);

    /// <inheritdoc />
    protected override IRelayCommand CreateCancelCommand()
        => new PortableRelayCommand(Cancel, () => CanBeCanceled, keepTargetAlive: true);
}