namespace Atc.XamlToolkit.Command;

/// <summary>
/// A generic command whose sole purpose is to relay its functionality to other
/// objects by invoking delegates. The default return value for the CanExecute
/// method is 'true'. This class allows you to accept command parameters in the
/// Execute and CanExecute callback methods.
/// </summary>
/// <typeparam name="T">The type of the command parameter.</typeparam>
public class RelayCommand<T> : RelayCommandBase<T>
{
    private readonly CanExecuteChangedEvent canExecuteChanged = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="RelayCommand{T}"/> class that can always execute.
    /// </summary>
    /// <param name="execute">The execution logic.</param>
    /// <param name="canExecute">The execution status logic.</param>
    /// <param name="keepTargetAlive">
    /// If true, the command holds its delegates' targets strongly, which keeps an object whose method one of
    /// them is alive. A lambda that captures variables does not need it: the command keeps its closure alive anyway.
    /// </param>
    /// <exception cref="ArgumentNullException">If the execute argument is null.</exception>
    public RelayCommand(
        Action<T> execute,
        Func<T, bool>? canExecute = null,
        bool keepTargetAlive = false)
        : base(
            execute,
            canExecute,
            keepTargetAlive)
    {
    }

    /// <summary>
    /// Occurs when changes occur that affect whether the command should execute.
    /// </summary>
    public override event EventHandler? CanExecuteChanged
    {
        add
        {
            if (wfCanExecute is not null)
            {
                canExecuteChanged.Add(value);
            }
        }

        remove
        {
            if (wfCanExecute is not null)
            {
                canExecuteChanged.Remove(value);
            }
        }
    }

    /// <inheritdoc />
    public override void RaiseCanExecuteChanged()
    {
        canExecuteChanged.Raise(this);
    }
}