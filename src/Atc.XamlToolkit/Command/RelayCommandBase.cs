namespace Atc.XamlToolkit.Command;

/// <summary>
/// Base class for relay commands that provides common functionality for command execution logic.
/// </summary>
public abstract class RelayCommandBase : IRelayCommand
{
    private readonly WeakAction? waExecute;
    private readonly WeakFunc<bool>? wfCanExecute;

    /// <summary>
    /// Gets a value indicating whether the command has execution status logic. A command without it
    /// can always execute, so it never raises <see cref="CanExecuteChanged"/>.
    /// </summary>
    protected bool HasCanExecute => wfCanExecute is not null;

    /// <summary>
    /// Initializes a new instance of the <see cref="RelayCommandBase"/> class.
    /// </summary>
    /// <param name="execute">The execution logic.</param>
    /// <param name="canExecute">The execution status logic.</param>
    /// <param name="keepTargetAlive">
    /// If true, the command holds its delegates' targets strongly, which keeps an object whose method one of
    /// them is alive. A lambda that captures variables does not need it: the command keeps its closure alive anyway.
    /// </param>
    /// <exception cref="ArgumentNullException">If the execute argument is null.</exception>
    protected RelayCommandBase(
        Action execute,
        Func<bool>? canExecute = null,
        bool keepTargetAlive = false)
    {
        ArgumentNullException.ThrowIfNull(execute);

        waExecute = new WeakAction(execute, keepTargetAlive);

        if (canExecute is not null)
        {
            wfCanExecute = new WeakFunc<bool>(canExecute, keepTargetAlive);
        }
    }

    /// <summary>
    /// Occurs when changes occur that affect whether the command should execute.
    /// </summary>
    public abstract event EventHandler? CanExecuteChanged;

    /// <inheritdoc />
    public abstract void RaiseCanExecuteChanged();

    /// <inheritdoc />
    public bool CanExecute(object? parameter)
        => wfCanExecute is null ||
           ((wfCanExecute.IsStatic || wfCanExecute.IsAlive) && wfCanExecute.Execute());

    /// <inheritdoc />
    public void Execute(object? parameter)
    {
        if (CanExecute(parameter)
            && waExecute is not null
            && (waExecute.IsStatic || waExecute.IsAlive))
        {
            waExecute.Execute();
        }
    }
}