// ReSharper disable InconsistentNaming
namespace Atc.XamlToolkit.Command;

/// <summary>
/// Base class for relay commands that provides common functionality for command execution logic.
/// </summary>
[SuppressMessage("Style", "IDE1006:Naming Styles", Justification = "OK")]
[SuppressMessage("Design", "CA1051:Do not declare visible instance fields", Justification = "OK")]
[SuppressMessage("StyleCop.CSharp.MaintainabilityRules", "SA1401:Fields should be private", Justification = "OK")]
[SuppressMessage("StyleCop.CSharp.NamingRules", "SA1304:Non-private readonly fields should begin with upper-case letter", Justification = "OK")]
public abstract class RelayCommandBase : IRelayCommand
{
    protected readonly WeakAction? waExecute;
    protected readonly WeakFunc<bool>? wfCanExecute;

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