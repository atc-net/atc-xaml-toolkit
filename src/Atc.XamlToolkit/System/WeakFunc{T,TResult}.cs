// ReSharper disable once CheckNamespace
namespace System;

/// <summary>
/// Stores a Func without causing a hard reference
/// to be created to the Func owner. The owner can be garbage collected at any time.
/// </summary>
/// <typeparam name="T">The type of the Func parameter.</typeparam>
/// <typeparam name="TResult">The type of the Func return value.</typeparam>
public sealed class WeakFunc<T, TResult> : WeakFunc<TResult>, IExecuteWithObjectAndResult
{
    private Func<T, TResult>? staticFunc;

    /// <summary>
    /// Initializes a new instance of the <see cref="WeakFunc{T, TResult}"/> class.
    /// </summary>
    /// <param name="func">The Func that will be associated to this instance.</param>
    /// <param name="keepTargetAlive">If true, the delegate's target is held strongly, which keeps the object
    /// whose method it is alive. A lambda that captures variables does not need it: its closure is kept
    /// alive anyway, by this instance, or for as long as the given owner lives.</param>
    public WeakFunc(
        Func<T, TResult>? func,
        bool keepTargetAlive = false)
        : this(func?.Target, func, keepTargetAlive)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WeakFunc{T, TResult}"/> class.
    /// </summary>
    /// <param name="target">The Func owner.</param>
    /// <param name="func">The Func that will be associated to this instance.</param>
    /// <param name="keepTargetAlive">If true, the delegate's target is held strongly, which keeps the object
    /// whose method it is alive. A lambda that captures variables does not need it: its closure is kept
    /// alive anyway, by this instance, or for as long as the given owner lives.</param>
    [SuppressMessage("Microsoft.Design", "CA1062:Validate arguments of public methods", MessageId = "1", Justification = "Method should fail with an exception if func is null.")]
    public WeakFunc(
        object? target,
        Func<T, TResult>? func,
        bool keepTargetAlive = false)
    {
        if (func!.Method.IsStatic)
        {
            staticFunc = func;

            if (target is not null)
            {
                // Keep a reference to the target to control the
                // WeakAction's lifetime.
                Reference = new WeakReference(target);
            }

            return;
        }

        Method = func.Method;
        FuncReference = new WeakReference(func.Target);

        // A lambda that captures variables has a compiler-generated closure as its target, and
        // only the delegate refers to it: keep it alive here, or for as long as the owner lives.
        LiveReference = keepTargetAlive || ClosureLifetime.IsHeldByTheDelegate(target, func.Target)
            ? func.Target
            : null;
        ClosureTie = LiveReference is null
            ? ClosureLifetime.TieToOwner(target, func.Target)
            : null;
        Reference = new WeakReference(target);
    }

    /// <inheritdoc />
    public override bool IsStatic => staticFunc is not null;

    /// <summary>
    /// Gets the name of the method that this WeakFunc represents.
    /// </summary>
    public override string MethodName
        => staticFunc is null
            ? Method!.Name
            : staticFunc.Method.Name;

    /// <summary>
    /// Gets a value indicating whether the Func owner is still alive, or if it was collected
    /// by the Garbage Collector already.
    /// </summary>
    public override bool IsAlive
    {
        get
        {
            // Snapshot the volatile fields so MarkForDeletion on another
            // thread cannot turn a passed null check into a deref-NRE.
            var localStaticFunc = staticFunc;
            var localReference = Reference;

            if (localStaticFunc is null && localReference is null)
            {
                return false;
            }

            return localStaticFunc is null
                ? localReference is not null && localReference.IsAlive
                : localReference is null || localReference.IsAlive;
        }
    }

    /// <summary>
    /// Executes the Func. This only happens if the Func owner
    /// is still alive.
    /// </summary>
    /// <param name="parameter">A parameter to be passed to the action.</param>
    /// <returns>The result of the Func stored as reference.</returns>
    public TResult Execute(T? parameter = default)
    {
        // Snapshot the volatile fields once. MarkForDeletion can null them
        // from another thread between a check and a dereference, so we must
        // not read Method twice.
        var localStaticFunc = staticFunc;
        if (localStaticFunc is not null)
        {
            return localStaticFunc(parameter!);
        }

        var funcTarget = FuncTarget;
        var localMethod = Method;

        if (!IsAlive
            || localMethod is null
            || (LiveReference is null && FuncReference is null)
            || funcTarget is null)
        {
            return default!;
        }

        return (TResult)localMethod.Invoke(
            funcTarget,
            BindingFlags.DoNotWrapExceptions,
            binder: null,
            new object[] { parameter! },
            culture: null)!;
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

    /// <summary>
    /// Sets all the functions that this WeakFunc contains to null,
    /// which is a signal for containing objects that this WeakFunc
    /// should be deleted.
    /// </summary>
    public override void MarkForDeletion()
    {
        staticFunc = null;
        base.MarkForDeletion();
    }
}