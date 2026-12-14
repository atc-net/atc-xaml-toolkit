namespace Atc.XamlToolkit;

/// <summary>
/// Receives exceptions that no caller can catch: those of an async command that runs through
/// <see cref="System.Windows.Input.ICommand.Execute"/>, and those of work given to <c>Post</c> of an <see cref="Threading.IUiDispatcher"/>.
/// </summary>
/// <remarks>
/// <para>
/// An async command passes on an exception thrown by its delegate, and a command parameter that cannot be converted.
/// Pass a handler to <c>RelayCommandAsync</c> or <c>RelayCommandAsync&lt;T&gt;</c>, or set
/// <see cref="Command.CommandErrorHandler.Default"/> for the commands that have none.
/// <see cref="OperationCanceledException"/> is not passed on, and <see cref="Command.IRelayCommandAsync.ExecuteAsync"/>
/// never calls the handler: there the exception reaches the code that awaits. Without a handler and without
/// <see cref="Command.CommandErrorHandler.Default"/>, a parameter that cannot be converted makes the command do
/// nothing, and an exception from the delegate escapes <see cref="System.Windows.Input.ICommand.Execute"/>, an
/// <c>async void</c> method. See <c>docs/Command/ErrorHandling.md</c>.
/// </para>
/// <para>
/// A UI dispatcher (<c>WpfUiDispatcher</c>, <c>WinUiDispatcher</c>, <c>AvaloniaUiDispatcher</c>,
/// <see cref="Threading.InlineUiDispatcher"/>) passes on the exceptions of the work given to <c>Post</c>, when it
/// was given a handler.
/// </para>
/// </remarks>
public interface IErrorHandler
{
    /// <summary>
    /// Handles an exception that no caller can catch.
    /// </summary>
    /// <param name="ex">The exception.</param>
    void HandleError(Exception ex);
}