// ReSharper disable once CheckNamespace
namespace Atc.XamlToolkit;

/// <summary>
/// Stores an Action without causing a hard reference
/// to be created to the Action's owner. The owner can be garbage collected at any time.
/// </summary>
/// <typeparam name="T">The type of the Action's parameter.</typeparam>
/// <remarks>The rules for how long the action lives are those of <see cref="WeakAction"/>.</remarks>
public sealed class WeakAction<T> : WeakAction, IExecuteWithObject
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WeakAction{T}"/> class.
    /// </summary>
    /// <param name="action">The action that will be associated to this instance.</param>
    /// <param name="keepTargetAlive">If true, the delegate's target is held strongly, which keeps the object
    /// whose method it is alive. A lambda that captures variables does not need it: its closure is kept
    /// alive anyway, by this instance, or for as long as the given owner lives.</param>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    public WeakAction(
        Action<T>? action,
        bool keepTargetAlive = false)
        : this(action?.Target, action, keepTargetAlive)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WeakAction{T}"/> class.
    /// </summary>
    /// <param name="target">The action's owner, or <see langword="null"/> for none.</param>
    /// <param name="action">The action that will be associated to this instance.</param>
    /// <param name="keepTargetAlive">If true, the delegate's target is held strongly, which keeps the object
    /// whose method it is alive. A lambda that captures variables does not need it: its closure is kept
    /// alive anyway, by this instance, or for as long as the given owner lives.</param>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    public WeakAction(
        object? target,
        Action<T>? action,
        bool keepTargetAlive = false)
        : base(target, action, keepTargetAlive)
    {
    }

    /// <summary>
    /// Executes the action. This only happens if the action's owner
    /// is still alive.
    /// </summary>
    /// <param name="parameter">A parameter to be passed to the action.</param>
    public void Execute(T? parameter = default)
    {
        if (Core.StaticDelegate is Action<T> staticAction)
        {
            // A static method has no target to lose: only its owner, when it has one, ends it.
            if (Core.IsAlive)
            {
                staticAction(parameter!);
            }

            return;
        }

        _ = Core.TryInvokeAction<T?>(parameter);
    }

    /// <summary>
    /// Executes the action with a parameter of type object. This parameter
    /// will be casted to T. This method implements <see cref="IExecuteWithObject.ExecuteWithObject" />
    /// and can be useful if you store multiple WeakAction{T} instances but don't know in advance
    /// what type T represents.
    /// </summary>
    /// <param name="parameter">The parameter that will be passed to the action after
    ///     being casted to T. It can be <see langword="null"/> when T is a reference type or a
    ///     nullable value type.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="parameter"/> is <see langword="null"/> and T is a value type that is not nullable.
    /// </exception>
    public void ExecuteWithObject(object? parameter)
    {
        if (parameter is null)
        {
            // A boxed default is null for a reference type or a nullable value type.
            if (default(T) is not null)
            {
                throw new ArgumentNullException(nameof(parameter));
            }

            Execute(default);
            return;
        }

        Execute((T)parameter);
    }
}