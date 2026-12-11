// ReSharper disable AsyncVoidMethod
namespace Atc.XamlToolkit.Command;

/// <summary>
/// A generic asynchronous command whose sole purpose is to relay its functionality to other
/// objects by invoking delegates. The default return value for the CanExecute method is 'true'.
/// This class allows you to accept command parameters in the Execute and CanExecute callback methods.
/// </summary>
/// <typeparam name="T">The type of the command parameter.</typeparam>
public class RelayCommandAsync<T> : RelayCommandAsyncBase<T>
{
    private EventHandler requerySuggestedLocal = null!;

    /// <summary>
    /// Initializes a new instance of the <see cref="RelayCommandAsync{T}"/> class that can always execute.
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
    public RelayCommandAsync(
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
    /// Initializes a new instance of the <see cref="RelayCommandAsync{T}"/> class with cancellation support.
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
    public RelayCommandAsync(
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
        add
        {
            EventHandler handler2;
            var canExecuteChanged = requerySuggestedLocal;

            do
            {
                handler2 = canExecuteChanged;
                var handler3 = (EventHandler)Delegate.Combine(handler2, value);
                canExecuteChanged = Interlocked.CompareExchange(
                    ref requerySuggestedLocal,
                    handler3,
                    handler2);
            }
            while (canExecuteChanged != handler2);

            CommandManager.RequerySuggested += value;
        }

        remove
        {
            EventHandler handler2;
            var canExecuteChanged = requerySuggestedLocal;

            do
            {
                handler2 = canExecuteChanged;
                var handler3 = (EventHandler)Delegate.Remove(handler2, value)!;
                canExecuteChanged = Interlocked.CompareExchange(
                    ref requerySuggestedLocal,
                    handler3,
                    handler2);
            }
            while (canExecuteChanged != handler2);

            CommandManager.RequerySuggested -= value;
        }
    }

    /// <summary>
    /// Raises the <see cref="CanExecuteChanged"/> event.
    /// </summary>
    public override void RaiseCanExecuteChanged()
    {
        CommandManager.InvalidateRequerySuggested();
    }
}