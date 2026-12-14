namespace Atc.XamlToolkit.Command;

/// <summary>
/// A generic command that relays its work to delegates, and works with WPF, WinUI and Avalonia alike. The
/// default return value for the CanExecute method is 'true'. This class allows you to accept command parameters
/// in the Execute and CanExecute callback methods.
/// </summary>
/// <typeparam name="T">The type of the command parameter.</typeparam>
/// <remarks>
/// <para>
/// It is for a library that references the core package and no platform package, such as view models shared by a
/// WPF and an Avalonia application: <c>[RelayCommand]</c> creates it there. A view binds to it through
/// <see cref="IRelayCommand{T}"/> as to the <c>RelayCommand&lt;T&gt;</c> of a platform package.
/// </para>
/// <para>
/// <see cref="CanExecuteChanged"/> is raised on the <see cref="SynchronizationContext"/> of the thread that
/// subscribed, so a control is updated on its own thread. Unlike the WPF <c>RelayCommand&lt;T&gt;</c>, the command
/// is not asked again after input: call <see cref="RaiseCanExecuteChanged"/> when what the execution status logic
/// reads changes, or use <c>[NotifyCanExecuteChangedFor]</c>.
/// </para>
/// </remarks>
public sealed class PortableRelayCommand<T> : RelayCommandBase<T>
{
    private readonly PortableCanExecuteChangedEvent canExecuteChanged = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="PortableRelayCommand{T}"/> class.
    /// </summary>
    /// <param name="execute">The execution logic.</param>
    /// <param name="canExecute">The execution status logic.</param>
    /// <param name="keepTargetAlive">
    /// If true, the command holds its delegates' targets strongly, which keeps an object whose method one of
    /// them is alive. A lambda that captures variables does not need it: the command keeps its closure alive anyway.
    /// </param>
    /// <exception cref="ArgumentNullException">If the execute argument is null.</exception>
    public PortableRelayCommand(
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
    /// Occurs when changes occur that affect whether the command should execute. A command without execution
    /// status logic keeps no handler.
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
        => canExecuteChanged.Raise(this);
}