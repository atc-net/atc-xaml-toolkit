namespace Atc.XamlToolkit.Command;

/// <summary>
/// Receives the exceptions of an async command that runs through <see cref="ICommand.Execute"/>: an exception thrown
/// by its delegate, and a command parameter that cannot be converted. Pass it to <c>RelayCommandAsync</c> or
/// <c>RelayCommandAsync&lt;T&gt;</c>, or set <see cref="CommandErrorHandler.Default"/> for the commands that have none.
/// </summary>
/// <remarks>
/// <see cref="OperationCanceledException"/> is not passed on, and <see cref="IRelayCommandAsync.ExecuteAsync"/> never
/// calls the handler: there the exception reaches the code that awaits. Without a handler and without
/// <see cref="CommandErrorHandler.Default"/>, a parameter that cannot be converted makes the command do nothing,
/// and an exception from the delegate escapes <see cref="ICommand.Execute"/>, an <c>async void</c> method. See
/// <c>docs/Command/ErrorHandling.md</c>.
/// </remarks>
public interface IErrorHandler
{
    /// <summary>
    /// Handles an exception thrown while a command ran.
    /// </summary>
    /// <param name="ex">The exception.</param>
    void HandleError(Exception ex);
}