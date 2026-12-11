// ReSharper disable once UnusedMemberInSuper.Global
// ReSharper disable once CheckNamespace
namespace System;

/// <summary>
/// Stores an <see cref="Action" /> without causing a hard reference
/// to be created to the Action's owner. The owner can be garbage collected at any time.
/// </summary>
public class WeakAction
{
    private Action? staticAction;

    /// <summary>
    /// Initializes a new instance of the <see cref="WeakAction" /> class.
    /// </summary>
    /// <param name="action">The action that will be associated to this instance.</param>
    /// <param name="keepTargetAlive">If true, the delegate's target is held strongly, which keeps the object
    /// whose method it is alive. A lambda that captures variables does not need it: its closure is kept
    /// alive anyway, by this instance, or for as long as the given owner lives.</param>
    public WeakAction(
        Action? action,
        bool keepTargetAlive = false)
        : this(action?.Target, action, keepTargetAlive)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WeakAction" /> class.
    /// </summary>
    /// <param name="target">The action's owner.</param>
    /// <param name="action">The action that will be associated to this instance.</param>
    /// <param name="keepTargetAlive">If true, the delegate's target is held strongly, which keeps the object
    /// whose method it is alive. A lambda that captures variables does not need it: its closure is kept
    /// alive anyway, by this instance, or for as long as the given owner lives.</param>
    public WeakAction(
        object? target,
        Action? action,
        bool keepTargetAlive = false)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (action.Method.IsStatic)
        {
            staticAction = action;

            if (target is not null)
            {
                // Keep a reference to the target to control the
                // WeakAction's lifetime.
                Reference = new WeakReference(target);
            }

            return;
        }

        Method = action.Method;
        ActionReference = new WeakReference(action.Target);

        // A lambda that captures variables has a compiler-generated closure as its target, and
        // only the delegate refers to it: keep it alive here, or for as long as the owner lives.
        LiveReference = keepTargetAlive || ClosureLifetime.IsHeldByTheDelegate(target, action.Target)
            ? action.Target
            : null;
        ClosureTie = LiveReference is null
            ? ClosureLifetime.TieToOwner(target, action.Target)
            : null;
        Reference = new WeakReference(target);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WeakAction"/> class.
    /// Initializes an empty instance of the <see cref="WeakAction" /> class.
    /// </summary>
    protected WeakAction()
    {
    }

    /// <summary>
    /// Gets a value indicating whether the WeakAction is static or not.
    /// </summary>
    public virtual bool IsStatic => staticAction is not null;

    /// <summary>
    /// Gets the name of the method that this WeakAction represents.
    /// </summary>
    public virtual string MethodName
        => staticAction is null
            ? Method!.Name
            : staticAction.Method.Name;

    /// <summary>
    /// Gets a value indicating whether the Action's owner is still alive, or if it was collected
    /// by the Garbage Collector already.
    /// </summary>
    public virtual bool IsAlive
    {
        get
        {
            // Snapshot the volatile fields so MarkForDeletion on another
            // thread cannot turn a passed null check into a deref-NRE.
            var localStaticAction = staticAction;
            var localReference = Reference;
            var localLiveReference = LiveReference;

            if (localStaticAction is null
                && localReference is null
                && localLiveReference is null)
            {
                return false;
            }

            if (localStaticAction is not null)
            {
                return localReference is null || localReference.IsAlive;
            }

            // Non static action
            if (localLiveReference is not null)
            {
                return true;
            }

            return localReference is not null && localReference.IsAlive;
        }
    }

    /// <summary>
    /// Gets the Action's owner. This object is stored as a <see cref="WeakReference" />.
    /// </summary>
    public object? Target => Reference?.Target;

    /// <summary>
    /// Gets or sets the <see cref="MethodInfo" /> corresponding to this WeakAction's
    /// method passed in the constructor.
    /// </summary>
    protected MethodInfo? Method { get; set; }

    /// <summary>
    /// Gets or sets a WeakReference to this WeakAction's action's target.
    /// This is not necessarily the same as
    /// <see cref="Reference" />, for example if the
    /// method is anonymous.
    /// </summary>
    protected WeakReference? ActionReference { get; set; }

    /// <summary>
    /// Gets or sets saves the <see cref="ActionReference"/> as a hard reference. This is
    /// used in relation with this instance's constructor and only if
    /// the constructor's keepTargetAlive parameter is true.
    /// </summary>
    protected object? LiveReference { get; set; }

    /// <summary>
    /// Gets or sets the tie that keeps a lambda's closure alive for as long as the owner given in the
    /// constructor lives, when that owner is another object than the closure.
    /// </summary>
    private protected ConditionalWeakTable<object, object>? ClosureTie { get; set; }

    /// <summary>
    /// Gets or sets a WeakReference to the target passed when constructing
    /// the WeakAction. This is not necessarily the same as
    /// <see cref="ActionReference" />, for example if the
    /// method is anonymous.
    /// </summary>
    protected WeakReference? Reference { get; set; }

    /// <summary>
    /// Gets the target of the weak reference.
    /// </summary>
    protected object? ActionTarget => LiveReference ?? ActionReference?.Target;

    /// <summary>
    /// Executes the action. This only happens if the action's owner
    /// is still alive.
    /// </summary>
    public void Execute()
    {
        // Snapshot the volatile fields once. MarkForDeletion can null them
        // from another thread between a check and a dereference, so we must
        // not read Method twice.
        var localStaticAction = staticAction;
        if (localStaticAction is not null)
        {
            localStaticAction();
            return;
        }

        var actionTarget = ActionTarget;
        var localMethod = Method;

        if (!IsAlive
            || localMethod is null
            || (LiveReference is null && ActionReference is null)
            || actionTarget is null)
        {
            return;
        }

        _ = localMethod.Invoke(
            actionTarget,
            BindingFlags.DoNotWrapExceptions,
            binder: null,
            parameters: null,
            culture: null);
    }

    /// <summary>
    /// Sets the reference that this instance stores to null.
    /// </summary>
    public virtual void MarkForDeletion()
    {
        // Release a tied closure now: the owner may live on, and the closure should not.
        var localReference = Reference;
        var localClosureTie = ClosureTie;

        if (localReference?.Target is { } owner)
        {
            localClosureTie?.Remove(owner);
        }

        ClosureTie = null;
        Reference = null;
        ActionReference = null;
        LiveReference = null;
        Method = null;
        staticAction = null;
    }
}