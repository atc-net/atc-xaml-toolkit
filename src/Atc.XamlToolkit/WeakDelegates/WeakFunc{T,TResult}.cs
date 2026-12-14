// ReSharper disable once CheckNamespace
namespace Atc.XamlToolkit;

/// <summary>
/// Stores a Func without causing a hard reference
/// to be created to the Func owner. The owner can be garbage collected at any time.
/// </summary>
/// <typeparam name="T">The type of the Func parameter.</typeparam>
/// <typeparam name="TResult">The type of the Func return value.</typeparam>
/// <remarks>The rules for how long the Func lives are those of <see cref="WeakAction"/>.</remarks>
public sealed class WeakFunc<T, TResult> : WeakFunc<TResult>, IExecuteWithObjectAndResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WeakFunc{T, TResult}"/> class.
    /// </summary>
    /// <param name="func">The Func that will be associated to this instance.</param>
    /// <param name="keepTargetAlive">If true, the delegate's target is held strongly, which keeps the object
    /// whose method it is alive. A lambda that captures variables does not need it: its closure is kept
    /// alive anyway, by this instance, or for as long as the given owner lives.</param>
    /// <exception cref="ArgumentNullException"><paramref name="func"/> is <see langword="null"/>.</exception>
    public WeakFunc(
        Func<T, TResult>? func,
        bool keepTargetAlive = false)
        : this(func?.Target, func, keepTargetAlive)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WeakFunc{T, TResult}"/> class.
    /// </summary>
    /// <param name="target">The Func owner, or <see langword="null"/> for none.</param>
    /// <param name="func">The Func that will be associated to this instance.</param>
    /// <param name="keepTargetAlive">If true, the delegate's target is held strongly, which keeps the object
    /// whose method it is alive. A lambda that captures variables does not need it: its closure is kept
    /// alive anyway, by this instance, or for as long as the given owner lives.</param>
    /// <exception cref="ArgumentNullException"><paramref name="func"/> is <see langword="null"/>.</exception>
    public WeakFunc(
        object? target,
        Func<T, TResult>? func,
        bool keepTargetAlive = false)
        : base(target, func, keepTargetAlive)
    {
    }

    /// <summary>
    /// Executes the Func. This only happens if the Func owner
    /// is still alive.
    /// </summary>
    /// <param name="parameter">A parameter to be passed to the action.</param>
    /// <returns>The result of the Func stored as reference, or the default of <typeparamref name="TResult"/> when it was not called.</returns>
    public TResult Execute(T? parameter = default)
    {
        if (Core.StaticDelegate is Func<T, TResult> staticFunc)
        {
            // A static method has no target to lose: only its owner, when it has one, ends it.
            return Core.IsAlive
                ? staticFunc(parameter!)
                : default!;
        }

        return Core.TryInvokeFunc<T?, TResult>(parameter, out var result)
            ? result
            : default!;
    }

    /// <summary>
    /// Executes the Func with a parameter of type object. This parameter
    /// will be casted to T. This method implements <see cref="IExecuteWithObject.ExecuteWithObject" />
    /// and can be useful if you store multiple WeakFunc{T} instances but don't know in advance
    /// what type T represents.
    /// </summary>
    /// <param name="parameter">The parameter that will be passed to the Func after
    /// being casted to T.</param>
    /// <returns>The result of the execution as object, to be casted to T.</returns>
    public object ExecuteWithObject(object parameter)
    {
        var parameterCasted = (T)parameter;
        return Execute(parameterCasted)!;
    }
}