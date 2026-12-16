namespace Atc.XamlToolkit.Behaviors;

/// <summary>
/// Adds a handler to a routed event with <c>handledEventsToo</c>, through the generic
/// <see cref="Avalonia.Interactivity.Interactive.AddHandler{TEventArgs}(Avalonia.Interactivity.RoutedEvent{TEventArgs}, EventHandler{TEventArgs}, Avalonia.Interactivity.RoutingStrategies, bool)"/>,
/// which calls the handler with its type known. The overload that takes a <see cref="Delegate"/> calls it through
/// <see cref="Delegate.DynamicInvoke(object[])"/>, which wraps an exception from the command in a
/// <see cref="System.Reflection.TargetInvocationException"/>.
/// </summary>
internal static class HandledEventsTooHandlers
{
    /// <summary>
    /// The routes of the CLR event of a routed event. Tunnel too would run the command twice for an event that both
    /// tunnels and bubbles, such as <c>KeyDown</c>.
    /// </summary>
    private const Avalonia.Interactivity.RoutingStrategies Routes =
        Avalonia.Interactivity.RoutingStrategies.Direct | Avalonia.Interactivity.RoutingStrategies.Bubble;

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, Func<Avalonia.Interactivity.Interactive, Avalonia.Interactivity.RoutedEvent, Action<object?>, Delegate>> Adders =
        new()
        {
            // Called directly once, so native AOT compiles the code every instantiation over a class shares
            [typeof(Avalonia.Interactivity.RoutedEventArgs)] = AddTyped<Avalonia.Interactivity.RoutedEventArgs>,
        };

    /// <summary>
    /// Adds a handler that calls <paramref name="callback"/> with the event args, also for an event another handler
    /// marked handled.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="callback">What the handler calls.</param>
    /// <returns>The handler added, for <see cref="Avalonia.Interactivity.Interactive.RemoveHandler(Avalonia.Interactivity.RoutedEvent, Delegate)"/>.</returns>
    public static Delegate Add(
        Avalonia.Interactivity.Interactive element,
        Avalonia.Interactivity.RoutedEvent routedEvent,
        Action<object?> callback)
        => Adders.GetOrAdd(routedEvent.EventArgsType, CreateAdder)(element, routedEvent, callback);

    [UnconditionalSuppressMessage("AOT", "IL3050:RequiresDynamicCode", Justification = "The type argument is a class (a RoutedEventArgs), whose instantiation shares the code compiled for AddTyped<RoutedEventArgs>.")]
    [UnconditionalSuppressMessage("Trimming", "IL2060:MakeGenericMethod", Justification = "AddTyped<TEventArgs> has no requirement on its type argument besides the RoutedEventArgs constraint, which the registered routed event meets.")]
    private static Func<Avalonia.Interactivity.Interactive, Avalonia.Interactivity.RoutedEvent, Action<object?>, Delegate> CreateAdder(
        Type eventArgsType)
        => typeof(HandledEventsTooHandlers)
            .GetMethod(nameof(AddTyped))!
            .MakeGenericMethod(eventArgsType)
            .CreateDelegate<Func<Avalonia.Interactivity.Interactive, Avalonia.Interactivity.RoutedEvent, Action<object?>, Delegate>>();

    /// <summary>
    /// Adds the handler with the event args type of the routed event.
    /// </summary>
    /// <typeparam name="TEventArgs">The event args type of the routed event.</typeparam>
    /// <param name="element">The element.</param>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="callback">What the handler calls.</param>
    /// <returns>The handler added.</returns>
    public static Delegate AddTyped<TEventArgs>(
        Avalonia.Interactivity.Interactive element,
        Avalonia.Interactivity.RoutedEvent routedEvent,
        Action<object?> callback)
        where TEventArgs : Avalonia.Interactivity.RoutedEventArgs
    {
        if (routedEvent is Avalonia.Interactivity.RoutedEvent<TEventArgs> typedEvent)
        {
            var handler = new EventHandler<TEventArgs>((_, e) => callback(e));
            element.AddHandler(typedEvent, handler, Routes, handledEventsToo: true);
            return handler;
        }

        // A routed event created without its event args type: only the overload that takes a Delegate is left
        var untypedHandler = new EventHandler<Avalonia.Interactivity.RoutedEventArgs>((_, e) => callback(e));
        element.AddHandler(routedEvent, untypedHandler, Routes, handledEventsToo: true);
        return untypedHandler;
    }
}