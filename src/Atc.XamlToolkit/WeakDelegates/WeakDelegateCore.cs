// ReSharper disable once CheckNamespace
namespace Atc.XamlToolkit;

/// <summary>
/// The state and the rules that <see cref="WeakAction"/>, <see cref="WeakAction{T}"/>, <see cref="WeakFunc{TResult}"/>
/// and <see cref="WeakFunc{T, TResult}"/> share: how the delegate is held, whether it is alive, and how its method
/// is called.
/// </summary>
/// <remarks>
/// <para>
/// A static delegate is held strongly. An instance delegate is held as its <see cref="MethodInfo"/> and a weak
/// reference to its target, so the weak delegate does not keep that object alive.
/// </para>
/// <para>
/// The owner, when one is given, decides how long the delegate lives: once it is collected, the delegate is no
/// longer alive. Without an owner, an instance delegate lives while this instance holds its target: a closure
/// (see <see cref="ClosureLifetime"/>), or any target with <c>keepTargetAlive</c>.
/// </para>
/// <para>
/// The members read each field once into a local: <see cref="MarkForDeletion"/> on another thread can clear them
/// between a check and a use.
/// </para>
/// </remarks>
internal sealed class WeakDelegateCore
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WeakDelegateCore"/> class, empty, for the protected constructors
    /// of the weak delegates: a derived class sets the state through their protected properties.
    /// </summary>
    public WeakDelegateCore()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="WeakDelegateCore"/> class.
    /// </summary>
    /// <param name="owner">The owner, or <see langword="null"/> for none.</param>
    /// <param name="delegate">The delegate.</param>
    /// <param name="keepTargetAlive">Whether to hold the delegate's target strongly.</param>
    public WeakDelegateCore(
        object? owner,
        Delegate @delegate,
        bool keepTargetAlive)
    {
        if (owner is not null)
        {
            Reference = new WeakReference(owner);
        }

        if (@delegate.Method.IsStatic)
        {
            StaticDelegate = @delegate;
            return;
        }

        Method = @delegate.Method;
        DelegateReference = new WeakReference(@delegate.Target);

        // A lambda that captures variables has a compiler-generated closure as its target, and
        // only the delegate refers to it: keep it alive here, or for as long as the owner lives.
        LiveReference = keepTargetAlive || ClosureLifetime.IsHeldByTheDelegate(owner, @delegate.Target)
            ? @delegate.Target
            : null;
        ClosureTie = LiveReference is null
            ? ClosureLifetime.TieToOwner(owner, @delegate.Target)
            : null;
    }

    /// <summary>
    /// Gets the delegate, when its method is static.
    /// </summary>
    public Delegate? StaticDelegate { get; private set; }

    /// <summary>
    /// Gets or sets the method of an instance delegate.
    /// </summary>
    public MethodInfo? Method { get; set; }

    /// <summary>
    /// Gets or sets a weak reference to the target of an instance delegate.
    /// </summary>
    public WeakReference? DelegateReference { get; set; }

    /// <summary>
    /// Gets or sets the target of an instance delegate, when it is held strongly.
    /// </summary>
    public object? LiveReference { get; set; }

    /// <summary>
    /// Gets or sets a weak reference to the owner, or <see langword="null"/> when no owner was given.
    /// </summary>
    public WeakReference? Reference { get; set; }

    /// <summary>
    /// Gets the target to call the method of an instance delegate on, or <see langword="null"/> when it is gone.
    /// </summary>
    public object? DelegateTarget => LiveReference ?? DelegateReference?.Target;

    /// <summary>
    /// Gets a value indicating whether the delegate's method is static.
    /// </summary>
    public bool IsStatic => StaticDelegate is not null;

    /// <summary>
    /// Gets the name of the delegate's method.
    /// </summary>
    public string MethodName => StaticDelegate?.Method.Name ?? Method!.Name;

    /// <summary>
    /// Gets a value indicating whether the delegate can still be called.
    /// </summary>
    public bool IsAlive
    {
        get
        {
            var staticDelegate = StaticDelegate;
            var reference = Reference;
            var liveReference = LiveReference;

            if (staticDelegate is not null)
            {
                return reference is null || reference.IsAlive;
            }

            if (reference is not null)
            {
                return reference.IsAlive;
            }

            return liveReference is not null;
        }
    }

    /// <summary>
    /// Gets or sets the tie that keeps a lambda's closure alive for as long as the owner lives, when the owner is
    /// another object than the closure.
    /// </summary>
    private ConditionalWeakTable<object, object>? ClosureTie { get; set; }

    /// <summary>
    /// Gets or sets the invoker made for the method of an instance delegate, with the method it was made for: a
    /// derived weak delegate can set <see cref="Method"/>.
    /// </summary>
    private InvokerEntry? Invoker { get; set; }

    /// <summary>
    /// Calls the method of an instance delegate without parameters and without a return value, when the delegate is
    /// alive and its target is not gone. An exception from the method is thrown as it is, not wrapped in a
    /// <see cref="TargetInvocationException"/>.
    /// </summary>
    /// <returns><see langword="true"/> when the method was called.</returns>
    public bool TryInvokeAction()
    {
        if (!TryGetCall(out var target, out var method))
        {
            return false;
        }

        var entry = Invoker;
        if (entry is null || !ReferenceEquals(entry.Method, method))
        {
            entry = new InvokerEntry(method, OpenInstanceInvokers.ForAction(method));
            Invoker = entry;
        }

        if (entry.Invoke is Action<object> invoke)
        {
            invoke(target);
        }
        else
        {
            InvokeByReflection(method, target, parameters: null);
        }

        return true;
    }

    /// <summary>
    /// Calls the method of an instance delegate with one parameter and without a return value, when the delegate is
    /// alive and its target is not gone. An exception from the method is thrown as it is.
    /// </summary>
    /// <typeparam name="T">The type of the parameter.</typeparam>
    /// <param name="argument">The argument.</param>
    /// <returns><see langword="true"/> when the method was called.</returns>
    public bool TryInvokeAction<T>(T argument)
    {
        if (!TryGetCall(out var target, out var method))
        {
            return false;
        }

        var entry = Invoker;
        if (entry is null || !ReferenceEquals(entry.Method, method))
        {
            entry = new InvokerEntry(method, OpenInstanceInvokers.ForAction<T>(method));
            Invoker = entry;
        }

        if (entry.Invoke is Action<object, T> invoke)
        {
            invoke(target, argument);
        }
        else
        {
            InvokeByReflection(method, target, [argument]);
        }

        return true;
    }

    /// <summary>
    /// Calls the method of an instance delegate without parameters and with a return value, when the delegate is
    /// alive and its target is not gone. An exception from the method is thrown as it is.
    /// </summary>
    /// <typeparam name="TResult">The type of the return value.</typeparam>
    /// <param name="result">The method's return value, when it was called; otherwise the default.</param>
    /// <returns><see langword="true"/> when the method was called.</returns>
    public bool TryInvokeFunc<TResult>(out TResult result)
    {
        if (!TryGetCall(out var target, out var method))
        {
            result = default!;
            return false;
        }

        var entry = Invoker;
        if (entry is null || !ReferenceEquals(entry.Method, method))
        {
            entry = new InvokerEntry(method, OpenInstanceInvokers.ForFunc<TResult>(method));
            Invoker = entry;
        }

        result = entry.Invoke is Func<object, TResult> invoke
            ? invoke(target)
            : (TResult)InvokeByReflection(method, target, parameters: null)!;
        return true;
    }

    /// <summary>
    /// Calls the method of an instance delegate with one parameter and with a return value, when the delegate is
    /// alive and its target is not gone. An exception from the method is thrown as it is.
    /// </summary>
    /// <typeparam name="T">The type of the parameter.</typeparam>
    /// <typeparam name="TResult">The type of the return value.</typeparam>
    /// <param name="argument">The argument.</param>
    /// <param name="result">The method's return value, when it was called; otherwise the default.</param>
    /// <returns><see langword="true"/> when the method was called.</returns>
    public bool TryInvokeFunc<T, TResult>(
        T argument,
        out TResult result)
    {
        if (!TryGetCall(out var target, out var method))
        {
            result = default!;
            return false;
        }

        var entry = Invoker;
        if (entry is null || !ReferenceEquals(entry.Method, method))
        {
            entry = new InvokerEntry(method, OpenInstanceInvokers.ForFunc<T, TResult>(method));
            Invoker = entry;
        }

        result = entry.Invoke is Func<object, T, TResult> invoke
            ? invoke(target, argument)
            : (TResult)InvokeByReflection(method, target, [argument])!;
        return true;
    }

    private static object? InvokeByReflection(
        MethodInfo method,
        object target,
        object?[]? parameters)
        => method.Invoke(
            target,
            BindingFlags.DoNotWrapExceptions,
            binder: null,
            parameters,
            culture: null);

    private bool TryGetCall(
        [NotNullWhen(true)] out object? target,
        [NotNullWhen(true)] out MethodInfo? method)
    {
        target = DelegateTarget;
        method = Method;

        return IsAlive
            && method is not null
            && (LiveReference is not null || DelegateReference is not null)
            && target is not null;
    }

    /// <summary>
    /// Clears the state, which marks the delegate as no longer alive, and releases a tied closure.
    /// </summary>
    public void MarkForDeletion()
    {
        // Release a tied closure now: the owner may live on, and the closure should not.
        var reference = Reference;
        var closureTie = ClosureTie;

        if (reference?.Target is { } owner)
        {
            closureTie?.Remove(owner);
        }

        ClosureTie = null;
        Reference = null;
        DelegateReference = null;
        LiveReference = null;
        Method = null;
        StaticDelegate = null;
        Invoker = null;
    }

    /// <summary>
    /// An invoker and the method it was made for; <see cref="Invoke"/> is <see langword="null"/> when the method is
    /// called through reflection.
    /// </summary>
    private sealed record InvokerEntry(
        MethodInfo Method,
        Delegate? Invoke);
}