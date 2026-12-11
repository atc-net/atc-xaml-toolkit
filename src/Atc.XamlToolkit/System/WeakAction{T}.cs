// ReSharper disable once CheckNamespace
namespace System;

/// <summary>
/// Stores an Action without causing a hard reference
/// to be created to the Action's owner. The owner can be garbage collected at any time.
/// </summary>
/// <typeparam name="T">The type of the Action's parameter.</typeparam>
public sealed class WeakAction<T> : WeakAction, IExecuteWithObject
{
    private Action<T>? staticAction;

    /// <summary>
    /// Initializes a new instance of the <see cref="WeakAction{T}"/> class.
    /// </summary>
    /// <param name="action">The action that will be associated to this instance.</param>
    /// <param name="keepTargetAlive">If true, the delegate's target is held strongly, which keeps the object
    /// whose method it is alive. A lambda that captures variables does not need it: its closure is kept
    /// alive anyway, by this instance, or for as long as the given owner lives.</param>
    public WeakAction(
        Action<T>? action,
        bool keepTargetAlive = false)
        : this(action?.Target, action, keepTargetAlive)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WeakAction{T}"/> class.
    /// </summary>
    /// <param name="target">The action's owner.</param>
    /// <param name="action">The action that will be associated to this instance.</param>
    /// <param name="keepTargetAlive">If true, the delegate's target is held strongly, which keeps the object
    /// whose method it is alive. A lambda that captures variables does not need it: its closure is kept
    /// alive anyway, by this instance, or for as long as the given owner lives.</param>
    public WeakAction(
        object? target,
        Action<T>? action,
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

    /// <inheritdoc />
    public override bool IsStatic => staticAction is not null;

    /// <summary>
    /// Gets the name of the method that this WeakAction represents.
    /// </summary>
    public override string MethodName
        => staticAction is null
            ? Method!.Name
            : staticAction.Method.Name;

    /// <summary>
    /// Gets a value indicating whether the Action's owner is still alive, or if it was collected
    /// by the Garbage Collector already.
    /// </summary>
    public override bool IsAlive
    {
        get
        {
            // Snapshot the volatile fields so MarkForDeletion on another
            // thread cannot turn a passed null check into a deref-NRE.
            var localStaticAction = staticAction;
            var localReference = Reference;

            if (localStaticAction is null && localReference is null)
            {
                return false;
            }

            return localStaticAction is null
                ? localReference is not null && localReference.IsAlive
                : localReference is null || localReference.IsAlive;
        }
    }

    /// <summary>
    /// Executes the action. This only happens if the action's owner
    /// is still alive.
    /// </summary>
    /// <param name="parameter">A parameter to be passed to the action.</param>
    public void Execute(T? parameter = default)
    {
        // Snapshot the volatile fields once. MarkForDeletion can null them
        // from another thread between a check and a dereference, so we must
        // not read Method twice.
        var localStaticAction = staticAction;
        if (localStaticAction is not null)
        {
            localStaticAction(parameter!);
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
            new object[] { parameter! },
            culture: null);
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

    /// <summary>
    /// Sets all the actions that this WeakAction contains to null,
    /// which is a signal for containing objects that this WeakAction
    /// should be deleted.
    /// </summary>
    public override void MarkForDeletion()
    {
        staticAction = null;
        base.MarkForDeletion();
    }
}