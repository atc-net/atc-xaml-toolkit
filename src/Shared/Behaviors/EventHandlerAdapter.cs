namespace Atc.XamlToolkit.Behaviors;

/// <summary>
/// Creates a handler for an event of any delegate type, which passes the event args to a callback: what
/// <c>EventToCommandBehavior</c> adds to the event it finds by name. The file is compiled into each platform package,
/// as an internal type of its own, so the packages share the code without depending on each other's internals.
/// </summary>
/// <remarks>
/// A handler with two parameters of reference types and no return value, such as <see cref="EventHandler"/> and
/// <c>EventHandler&lt;TEventArgs&gt;</c> of a class, binds to <see cref="OnEventRaised"/>, which takes any reference
/// types (delegate parameter contravariance), so most events need no compiled code. Any other handler (a struct
/// parameter such as WPF's <c>DependencyPropertyChangedEventArgs</c>, one or no parameter, a return value) is bridged
/// with an expression compiled once per handler type.
/// </remarks>
internal sealed class EventHandlerAdapter
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, Func<Action<object?>, Delegate>> CompiledFactories = new();

    private static readonly System.Reflection.MethodInfo OnEventRaisedMethod =
        typeof(EventHandlerAdapter).GetMethod(nameof(OnEventRaised))!;

    private readonly Action<object?> callback;

    private EventHandlerAdapter(Action<object?> callback)
        => this.callback = callback;

    /// <summary>
    /// Creates a handler of the delegate type that calls the callback with the event args.
    /// </summary>
    /// <param name="handlerType">The handler type of the event (<see cref="System.Reflection.EventInfo.EventHandlerType"/>).</param>
    /// <param name="callback">
    /// Called when the event is raised, with the event args: the second parameter of the handler, its only parameter,
    /// or <see langword="null"/> when it has none.
    /// </param>
    /// <returns>The handler, to add to the event and later remove from it.</returns>
    public static Delegate Create(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)] Type handlerType,
        Action<object?> callback)
    {
        ArgumentNullException.ThrowIfNull(handlerType);
        ArgumentNullException.ThrowIfNull(callback);

        var invokeMethod = handlerType.GetMethod(nameof(Action.Invoke))
            ?? throw new ArgumentException($"'{handlerType.Name}' is not a delegate type.", nameof(handlerType));
        var parameters = invokeMethod.GetParameters();

        if (invokeMethod.ReturnType == typeof(void) &&
            parameters.Length == 2 &&
            Array.TrueForAll(parameters, x => x.ParameterType is { IsValueType: false, IsByRef: false, IsPointer: false }))
        {
            return Delegate.CreateDelegate(handlerType, new EventHandlerAdapter(callback), OnEventRaisedMethod);
        }

        return CompiledFactories.GetOrAdd(
            handlerType,
            static (type, invoke) => CreateCompiledFactory(type, invoke),
            invokeMethod)(callback);
    }

    /// <summary>
    /// The handler of an event whose handler takes two parameters of reference types.
    /// </summary>
    /// <param name="sender">The sender of the event.</param>
    /// <param name="eventArgs">The event args.</param>
    public void OnEventRaised(
        object? sender,
        object? eventArgs)
        => callback(eventArgs);

    /// <summary>
    /// Compiles a factory that makes a handler of the delegate type for a callback, so a handler type is compiled once,
    /// however often an event of it is attached.
    /// </summary>
    private static Func<Action<object?>, Delegate> CreateCompiledFactory(
        Type handlerType,
        System.Reflection.MethodInfo invokeMethod)
    {
        var handlerParameters = invokeMethod
            .GetParameters()
            .Select(x => System.Linq.Expressions.Expression.Parameter(x.ParameterType, x.Name))
            .ToArray();

        System.Linq.Expressions.Expression eventArgs = handlerParameters.Length switch
        {
            0 => System.Linq.Expressions.Expression.Constant(null, typeof(object)),
            1 => System.Linq.Expressions.Expression.Convert(handlerParameters[0], typeof(object)),
            _ => System.Linq.Expressions.Expression.Convert(handlerParameters[1], typeof(object)),
        };

        var callbackParameter = System.Linq.Expressions.Expression.Parameter(typeof(Action<object?>), "callback");
        System.Linq.Expressions.Expression body = System.Linq.Expressions.Expression.Invoke(callbackParameter, eventArgs);

        if (invokeMethod.ReturnType != typeof(void))
        {
            body = System.Linq.Expressions.Expression.Block(body, System.Linq.Expressions.Expression.Default(invokeMethod.ReturnType));
        }

        var handler = System.Linq.Expressions.Expression.Lambda(handlerType, body, handlerParameters);
        return System.Linq.Expressions.Expression
            .Lambda<Func<Action<object?>, Delegate>>(handler, callbackParameter)
            .Compile();
    }
}