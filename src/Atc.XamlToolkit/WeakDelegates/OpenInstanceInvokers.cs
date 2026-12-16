// ReSharper disable once CheckNamespace
namespace Atc.XamlToolkit;

/// <summary>
/// Makes the delegates that call the method of an instance delegate on a target given as <see cref="object"/>, so
/// <see cref="WeakDelegateCore"/> calls it as a delegate instead of through <c>MethodInfo.Invoke</c>, which costs an
/// argument array, boxing and the reflection call on every call.
/// </summary>
/// <remarks>
/// <para>
/// Each invoker is made once per method and invoker type, on the first call, and kept for as long as the method
/// can be reached (a collectible assembly can still be unloaded).
/// </para>
/// <para>
/// <see langword="null"/> means the method is called through reflection, as before: a method of a value type, a
/// method whose signature does not fit the invoker type, and a runtime that cannot make the generic method (Native
/// AOT without its code).
/// </para>
/// </remarks>
internal static class OpenInstanceInvokers
{
    private static readonly ConditionalWeakTable<MethodInfo, ConcurrentDictionary<Type, Delegate?>> Cache = new();

    /// <summary>
    /// Gets the invoker of a method without parameters and without a return value.
    /// </summary>
    /// <param name="method">The method of an instance delegate.</param>
    /// <returns>The invoker, or <see langword="null"/> when the method is called through reflection.</returns>
    public static Action<object>? ForAction(MethodInfo method)
        => (Action<object>?)Get(
            method,
            typeof(Action<object>),
            nameof(CreateAction),
            []);

    /// <summary>
    /// Gets the invoker of a method with one parameter and without a return value.
    /// </summary>
    /// <typeparam name="T">The type of the parameter.</typeparam>
    /// <param name="method">The method of an instance delegate.</param>
    /// <returns>The invoker, or <see langword="null"/> when the method is called through reflection.</returns>
    public static Action<object, T>? ForAction<T>(MethodInfo method)
        => (Action<object, T>?)Get(
            method,
            typeof(Action<object, T>),
            nameof(CreateActionWithArgument),
            [typeof(T)]);

    /// <summary>
    /// Gets the invoker of a method without parameters and with a return value.
    /// </summary>
    /// <typeparam name="TResult">The type of the return value.</typeparam>
    /// <param name="method">The method of an instance delegate.</param>
    /// <returns>The invoker, or <see langword="null"/> when the method is called through reflection.</returns>
    public static Func<object, TResult>? ForFunc<TResult>(MethodInfo method)
        => (Func<object, TResult>?)Get(
            method,
            typeof(Func<object, TResult>),
            nameof(CreateFunc),
            [typeof(TResult)]);

    /// <summary>
    /// Gets the invoker of a method with one parameter and with a return value.
    /// </summary>
    /// <typeparam name="T">The type of the parameter.</typeparam>
    /// <typeparam name="TResult">The type of the return value.</typeparam>
    /// <param name="method">The method of an instance delegate.</param>
    /// <returns>The invoker, or <see langword="null"/> when the method is called through reflection.</returns>
    public static Func<object, T, TResult>? ForFunc<T, TResult>(
        MethodInfo method)
        => (Func<object, T, TResult>?)Get(
            method,
            typeof(Func<object, T, TResult>),
            nameof(CreateFuncWithArgument),
            [typeof(T), typeof(TResult)]);

    /// <summary>
    /// The factories are public, in this internal class, so they are found without reaching for non-public members.
    /// </summary>
    /// <typeparam name="TTarget">The type that declares the method.</typeparam>
    /// <param name="method">The method of an instance delegate.</param>
    /// <returns>The invoker that casts the target to <typeparamref name="TTarget"/> and calls the method on it.</returns>
    public static Action<object> CreateAction<TTarget>(MethodInfo method)
        where TTarget : class
    {
        var invoke = (Action<TTarget>)Delegate.CreateDelegate(typeof(Action<TTarget>), method);
        return target => invoke((TTarget)target);
    }

    public static Action<object, T> CreateActionWithArgument<TTarget, T>(
        MethodInfo method)
        where TTarget : class
    {
        var invoke = (Action<TTarget, T>)Delegate.CreateDelegate(typeof(Action<TTarget, T>), method);
        return (target, argument) => invoke((TTarget)target, argument);
    }

    public static Func<object, TResult> CreateFunc<TTarget, TResult>(
        MethodInfo method)
        where TTarget : class
    {
        var invoke = (Func<TTarget, TResult>)Delegate.CreateDelegate(typeof(Func<TTarget, TResult>), method);
        return target => invoke((TTarget)target);
    }

    public static Func<object, T, TResult> CreateFuncWithArgument<TTarget, T, TResult>(
        MethodInfo method)
        where TTarget : class
    {
        var invoke = (Func<TTarget, T, TResult>)Delegate.CreateDelegate(typeof(Func<TTarget, T, TResult>), method);
        return (target, argument) => invoke((TTarget)target, argument);
    }

    private static Delegate? Get(
        MethodInfo method,
        Type invokerType,
        string factoryName,
        Type[] typeArguments)
    {
        var invokers = Cache.GetValue(method, static _ => new ConcurrentDictionary<Type, Delegate?>());
        if (invokers.TryGetValue(invokerType, out var invoker))
        {
            return invoker;
        }

        invoker = Create(method, factoryName, typeArguments);
        return invokers.GetOrAdd(invokerType, invoker);
    }

    private static Delegate? Create(
        MethodInfo method,
        string factoryName,
        Type[] typeArguments)
    {
        var declaringType = method.DeclaringType;
        if (method.IsStatic
            || declaringType is null
            || declaringType.IsValueType
            || declaringType.ContainsGenericParameters)
        {
            return null;
        }

        try
        {
            var factory = typeof(OpenInstanceInvokers)
                .GetMethod(factoryName, BindingFlags.Public | BindingFlags.Static)!
                .MakeGenericMethod([declaringType, .. typeArguments]);

            return (Delegate?)factory.Invoke(
                obj: null,
                BindingFlags.DoNotWrapExceptions,
                binder: null,
                [method],
                culture: null);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or NotSupportedException or MemberAccessException)
        {
            // The signature does not fit the invoker type, or the runtime cannot make the generic method.
            return null;
        }
    }
}