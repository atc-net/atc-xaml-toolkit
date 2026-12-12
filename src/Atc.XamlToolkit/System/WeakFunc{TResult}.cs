// ReSharper disable once CheckNamespace
namespace System;

/// <summary>
/// Stores a <see cref="Func{TResult}" /> without causing a hard reference
/// to be created to the Func owner. The owner can be garbage collected at any time.
/// </summary>
/// <typeparam name="TResult">The type of the Func return value.</typeparam>
/// <remarks>The rules for how long the Func lives are those of <see cref="WeakAction"/>.</remarks>
public class WeakFunc<TResult>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WeakFunc{TResult}"/> class.
    /// </summary>
    /// <param name="func">The Func that will be associated to this instance.</param>
    /// <param name="keepTargetAlive">If true, the delegate's target is held strongly, which keeps the object
    /// whose method it is alive. A lambda that captures variables does not need it: its closure is kept
    /// alive anyway, by this instance, or for as long as the given owner lives.</param>
    /// <exception cref="ArgumentNullException"><paramref name="func"/> is <see langword="null"/>.</exception>
    public WeakFunc(
        Func<TResult>? func,
        bool keepTargetAlive = false)
        : this(func?.Target, func, keepTargetAlive)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WeakFunc{TResult}"/> class.
    /// </summary>
    /// <param name="target">The Func owner, or <see langword="null"/> for none.</param>
    /// <param name="func">The Func that will be associated to this instance.</param>
    /// <param name="keepTargetAlive">If true, the delegate's target is held strongly, which keeps the object
    /// whose method it is alive. A lambda that captures variables does not need it: its closure is kept
    /// alive anyway, by this instance, or for as long as the given owner lives.</param>
    /// <exception cref="ArgumentNullException"><paramref name="func"/> is <see langword="null"/>.</exception>
    public WeakFunc(
        object? target,
        Func<TResult>? func,
        bool keepTargetAlive = false)
        : this(target, (Delegate?)func, keepTargetAlive)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WeakFunc{TResult}"/> class.
    /// </summary>
    protected WeakFunc()
        => Core = new WeakDelegateCore();

    /// <summary>
    /// Initializes a new instance of the <see cref="WeakFunc{TResult}"/> class for a Func of any type.
    /// </summary>
    /// <param name="target">The Func owner, or <see langword="null"/> for none.</param>
    /// <param name="func">The Func.</param>
    /// <param name="keepTargetAlive">Whether to hold the Func's target strongly.</param>
    private protected WeakFunc(
        object? target,
        Delegate? func,
        bool keepTargetAlive)
    {
        ArgumentNullException.ThrowIfNull(func);

        Core = new WeakDelegateCore(target, func, keepTargetAlive);
    }

    /// <summary>
    /// Gets a value indicating whether this instance is static.
    /// </summary>
    public virtual bool IsStatic => Core.IsStatic;

    /// <summary>
    /// Gets the name of the method that this WeakFunc represents.
    /// </summary>
    public virtual string MethodName => Core.MethodName;

    /// <summary>
    /// Gets a value indicating whether the Func owner is still alive, or if it was collected
    /// by the Garbage Collector already.
    /// </summary>
    public virtual bool IsAlive => Core.IsAlive;

    /// <summary>
    /// Gets the Func owner. This object is stored as a.
    /// <see cref="WeakReference" />.
    /// </summary>
    public object? Target => Core.Reference?.Target;

    /// <summary>
    /// Gets or sets the <see cref="MethodInfo" /> corresponding to this WeakFunc.
    /// method passed in the constructor.
    /// </summary>
    protected MethodInfo? Method
    {
        get => Core.Method;
        set => Core.Method = value;
    }

    /// <summary>
    /// Gets or sets a WeakReference to this WeakFunc action's target.
    /// This is not necessarily the same as
    /// <see cref="Reference" />, for example if the
    /// method is anonymous.
    /// </summary>
    protected WeakReference? FuncReference
    {
        get => Core.DelegateReference;
        set => Core.DelegateReference = value;
    }

    /// <summary>
    /// Gets or sets the Func's target as a hard reference: a lambda's closure without another owner, or any
    /// target when the constructor's keepTargetAlive parameter is true.
    /// </summary>
    protected object? LiveReference
    {
        get => Core.LiveReference;
        set => Core.LiveReference = value;
    }

    /// <summary>
    /// Gets or sets a WeakReference to the target passed when constructing
    /// the WeakFunc, or <see langword="null"/> when none was passed. This is not necessarily the same as
    /// <see cref="FuncReference" />, for example if the
    /// method is anonymous.
    /// </summary>
    protected WeakReference? Reference
    {
        get => Core.Reference;
        set => Core.Reference = value;
    }

    /// <summary>
    /// Gets the owner of the Func that was passed as parameter.
    /// This is not necessarily the same as
    /// <see cref="Target" />, for example if the
    /// method is anonymous.
    /// </summary>
    protected object? FuncTarget => Core.DelegateTarget;

    /// <summary>
    /// Gets the state and rules shared by the weak delegates.
    /// </summary>
    private protected WeakDelegateCore Core { get; }

    /// <summary>
    /// Executes the action. This only happens if the Func owner
    /// is still alive.
    /// </summary>
    /// <returns>The result of the Func stored as reference, or the default of <typeparamref name="TResult"/> when it was not called.</returns>
    public TResult Execute()
    {
        if (Core.StaticDelegate is Func<TResult> staticFunc)
        {
            // A static method has no target to lose: only its owner, when it has one, ends it.
            return Core.IsAlive
                ? staticFunc()
                : default!;
        }

        return Core.TryInvoke(parameters: null, out var result)
            ? (TResult)result!
            : default!;
    }

    /// <summary>
    /// Sets the reference that this instance stores to null.
    /// </summary>
    public virtual void MarkForDeletion()
        => Core.MarkForDeletion();
}