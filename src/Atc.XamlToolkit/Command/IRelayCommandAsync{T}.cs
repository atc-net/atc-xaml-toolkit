namespace Atc.XamlToolkit.Command;

/// <summary>
/// A command that runs an asynchronous delegate with a parameter of type <typeparamref name="T"/>.
/// </summary>
/// <typeparam name="T">The parameter type. See <see cref="IRelayCommand{T}"/>.</typeparam>
/// <remarks>
/// <see cref="IsExecuting"/> and <see cref="Cancel"/> are declared again here, as before
/// <see cref="IRelayCommandAsync{T}"/> derived from <see cref="IRelayCommandAsync"/>: code compiled against an
/// earlier version uses them here. One member implements both.
/// </remarks>
public interface IRelayCommandAsync<in T> : IRelayCommand<T>, IRelayCommandAsync
{
    /// <inheritdoc cref="IRelayCommandAsync.IsExecuting" />
    new bool IsExecuting { get; }

    /// <inheritdoc cref="IRelayCommandAsync.Cancel" />
    new void Cancel();

    /// <summary>
    /// Runs the command with <paramref name="parameter"/> and returns the run. An exception from the delegate
    /// reaches the caller.
    /// </summary>
    /// <param name="parameter">The command parameter.</param>
    /// <returns>A <see cref="Task"/> that completes when the run ends.</returns>
    Task ExecuteAsync(T parameter);

    /// <inheritdoc />
    /// <exception cref="ArgumentException"><paramref name="parameter"/> is not a <typeparamref name="T"/> and cannot be converted to one.</exception>
    /// <exception cref="FormatException">The text of <paramref name="parameter"/> is not a <typeparamref name="T"/>.</exception>
    /// <exception cref="OverflowException"><paramref name="parameter"/> is out of the range of <typeparamref name="T"/>.</exception>
    Task IRelayCommandAsync.ExecuteAsync(object? parameter)
        => CommandParameterConverter.Convert<T>(parameter) switch
        {
            null => ExecuteAsync(default(T)!),
            T value => ExecuteAsync(value),
            var other => throw new ArgumentException($"The command parameter is a {other.GetType().Name}, which cannot be converted to {typeof(T).Name}.", nameof(parameter)),
        };
}