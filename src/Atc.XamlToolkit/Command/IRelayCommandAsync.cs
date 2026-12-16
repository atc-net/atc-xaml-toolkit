namespace Atc.XamlToolkit.Command;

/// <summary>
/// A command that runs an asynchronous delegate, reports whether a run is in progress, and can cancel it.
/// </summary>
/// <remarks>
/// Every async command of the toolkit is an <see cref="IRelayCommandAsync"/>, the generic ones through
/// <see cref="IRelayCommandAsync{T}"/>. <see cref="ICommand.Execute"/> starts a run and handles its exceptions
/// (see <see cref="IErrorHandler"/>); <see cref="ExecuteAsync"/> returns the run, and its exceptions reach the caller.
/// </remarks>
public interface IRelayCommandAsync : IRelayCommand, IDisposable
{
    /// <summary>
    /// Gets a value indicating whether a run is in progress.
    /// </summary>
    bool IsExecuting { get; }

    /// <summary>
    /// Gets a value indicating whether <see cref="Cancel"/> would cancel something: a run in progress has a
    /// <see cref="CancellationToken"/> that is not cancelled yet. Always false for a command whose delegate takes no
    /// token. Raises <c>PropertyChanged</c> when a run with a token starts or ends, and when <see cref="Cancel"/>
    /// cancels one.
    /// </summary>
    bool CanBeCanceled { get; }

    /// <summary>
    /// Gets a value indicating whether a run in progress was asked to cancel and has not ended yet, such as to show
    /// "Cancelling..." while the delegate winds down. False again once that run ends. Raises <c>PropertyChanged</c>
    /// as <see cref="CanBeCanceled"/> does.
    /// </summary>
    bool IsCancellationRequested { get; }

    /// <summary>
    /// Gets a command that calls <see cref="Cancel"/>, and can execute while <see cref="CanBeCanceled"/> is true, so a
    /// Cancel button bound to it is enabled only while there is a run to cancel. The same instance every time.
    /// </summary>
    IRelayCommand CancelCommand { get; }

    /// <summary>
    /// Runs the command and returns the run. An exception from the delegate reaches the caller.
    /// </summary>
    /// <param name="parameter">
    /// The command parameter. A generic command converts it to its parameter type the way <see cref="ICommand.Execute"/>
    /// does, and throws when it cannot: <see cref="ArgumentException"/> for a value of another type,
    /// <see cref="FormatException"/> or <see cref="OverflowException"/> for text that is not a value of the type.
    /// </param>
    /// <returns>A <see cref="Task"/> that completes when the run ends.</returns>
    Task ExecuteAsync(object? parameter);

    /// <summary>
    /// Cancels the runs in progress, through the <see cref="CancellationToken"/> passed to a delegate that takes one.
    /// </summary>
    void Cancel();
}