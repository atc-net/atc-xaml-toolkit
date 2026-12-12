// ReSharper disable once UnusedMemberInSuper.Global
// ReSharper disable once CheckNamespace
namespace System;

/// <summary>
/// Stores an <see cref="Action" /> without causing a hard reference
/// to be created to the Action's owner. The owner can be garbage collected at any time.
/// </summary>
/// <remarks>
/// The owner, when one is given, decides how long the action lives. Without an owner, an instance action lives
/// while this instance holds its target: a lambda's closure, or any target with <c>keepTargetAlive</c>.
/// </remarks>
public class WeakAction
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WeakAction" /> class.
    /// </summary>
    /// <param name="action">The action that will be associated to this instance.</param>
    /// <param name="keepTargetAlive">If true, the delegate's target is held strongly, which keeps the object
    /// whose method it is alive. A lambda that captures variables does not need it: its closure is kept
    /// alive anyway, by this instance, or for as long as the given owner lives.</param>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    public WeakAction(
        Action? action,
        bool keepTargetAlive = false)
        : this(action?.Target, action, keepTargetAlive)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WeakAction" /> class.
    /// </summary>
    /// <param name="target">The action's owner, or <see langword="null"/> for none.</param>
    /// <param name="action">The action that will be associated to this instance.</param>
    /// <param name="keepTargetAlive">If true, the delegate's target is held strongly, which keeps the object
    /// whose method it is alive. A lambda that captures variables does not need it: its closure is kept
    /// alive anyway, by this instance, or for as long as the given owner lives.</param>
    /// <exception cref="ArgumentNullException"><paramref name="action"/> is <see langword="null"/>.</exception>
    public WeakAction(
        object? target,
        Action? action,
        bool keepTargetAlive = false)
        : this(target, (Delegate?)action, keepTargetAlive)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WeakAction"/> class.
    /// Initializes an empty instance of the <see cref="WeakAction" /> class.
    /// </summary>
    protected WeakAction()
        => Core = new WeakDelegateCore();

    /// <summary>
    /// Initializes a new instance of the <see cref="WeakAction" /> class for an action of any type.
    /// </summary>
    /// <param name="target">The action's owner, or <see langword="null"/> for none.</param>
    /// <param name="action">The action.</param>
    /// <param name="keepTargetAlive">Whether to hold the action's target strongly.</param>
    private protected WeakAction(
        object? target,
        Delegate? action,
        bool keepTargetAlive)
    {
        ArgumentNullException.ThrowIfNull(action);

        Core = new WeakDelegateCore(target, action, keepTargetAlive);
    }

    /// <summary>
    /// Gets a value indicating whether the WeakAction is static or not.
    /// </summary>
    public virtual bool IsStatic => Core.IsStatic;

    /// <summary>
    /// Gets the name of the method that this WeakAction represents.
    /// </summary>
    public virtual string MethodName => Core.MethodName;

    /// <summary>
    /// Gets a value indicating whether the Action's owner is still alive, or if it was collected
    /// by the Garbage Collector already.
    /// </summary>
    public virtual bool IsAlive => Core.IsAlive;

    /// <summary>
    /// Gets the Action's owner. This object is stored as a <see cref="WeakReference" />.
    /// </summary>
    public object? Target => Core.Reference?.Target;

    /// <summary>
    /// Gets or sets the <see cref="MethodInfo" /> corresponding to this WeakAction's
    /// method passed in the constructor.
    /// </summary>
    protected MethodInfo? Method
    {
        get => Core.Method;
        set => Core.Method = value;
    }

    /// <summary>
    /// Gets or sets a WeakReference to this WeakAction's action's target.
    /// This is not necessarily the same as
    /// <see cref="Reference" />, for example if the
    /// method is anonymous.
    /// </summary>
    protected WeakReference? ActionReference
    {
        get => Core.DelegateReference;
        set => Core.DelegateReference = value;
    }

    /// <summary>
    /// Gets or sets the action's target as a hard reference: a lambda's closure without another owner, or any
    /// target when the constructor's keepTargetAlive parameter is true.
    /// </summary>
    protected object? LiveReference
    {
        get => Core.LiveReference;
        set => Core.LiveReference = value;
    }

    /// <summary>
    /// Gets or sets a WeakReference to the target passed when constructing
    /// the WeakAction, or <see langword="null"/> when none was passed. This is not necessarily the same as
    /// <see cref="ActionReference" />, for example if the
    /// method is anonymous.
    /// </summary>
    protected WeakReference? Reference
    {
        get => Core.Reference;
        set => Core.Reference = value;
    }

    /// <summary>
    /// Gets the target of the weak reference.
    /// </summary>
    protected object? ActionTarget => Core.DelegateTarget;

    /// <summary>
    /// Gets the state and rules shared by the weak delegates.
    /// </summary>
    private protected WeakDelegateCore Core { get; }

    /// <summary>
    /// Executes the action. This only happens if the action's owner
    /// is still alive.
    /// </summary>
    public void Execute()
    {
        if (Core.StaticDelegate is Action staticAction)
        {
            // A static method has no target to lose: only its owner, when it has one, ends it.
            if (Core.IsAlive)
            {
                staticAction();
            }

            return;
        }

        _ = Core.TryInvoke(parameters: null, out _);
    }

    /// <summary>
    /// Sets the reference that this instance stores to null.
    /// </summary>
    public virtual void MarkForDeletion()
        => Core.MarkForDeletion();
}