// ReSharper disable InvertIf
// ReSharper disable UnusedParameter.Local
namespace Atc.XamlToolkit.Behaviors;

/// <summary>
/// Behavior that executes a command when a specified event is raised.
/// </summary>
[SuppressMessage("", "MA0015:The expression does not match a parameter", Justification = "OK")]
public class EventToCommandBehavior : Avalonia.Xaml.Interactivity.Behavior<Avalonia.Interactivity.Interactive>
{
    /// <summary>
    /// Styled property for the event name to listen to.
    /// </summary>
    public static readonly StyledProperty<string> EventNameProperty =
        AvaloniaProperty.Register<EventToCommandBehavior, string>(nameof(EventName), string.Empty);

    /// <summary>
    /// Styled property for the command to execute.
    /// </summary>
    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<EventToCommandBehavior, ICommand?>(nameof(Command));

    /// <summary>
    /// Styled property for the command parameter.
    /// </summary>
    public static readonly StyledProperty<object?> CommandParameterProperty =
        AvaloniaProperty.Register<EventToCommandBehavior, object?>(nameof(CommandParameter));

    /// <summary>
    /// Styled property to determine if event arguments should be passed to the command.
    /// </summary>
    public static readonly StyledProperty<bool> PassEventArgsToCommandProperty =
        AvaloniaProperty.Register<EventToCommandBehavior, bool>(nameof(PassEventArgsToCommand), defaultValue: false);

    /// <summary>
    /// Styled property for the converter of the event args.
    /// </summary>
    public static readonly StyledProperty<Avalonia.Data.Converters.IValueConverter?> EventArgsConverterProperty =
        AvaloniaProperty.Register<EventToCommandBehavior, Avalonia.Data.Converters.IValueConverter?>(nameof(EventArgsConverter));

    /// <summary>
    /// Styled property for the parameter of the event args converter.
    /// </summary>
    public static readonly StyledProperty<object?> EventArgsConverterParameterProperty =
        AvaloniaProperty.Register<EventToCommandBehavior, object?>(nameof(EventArgsConverterParameter));

    /// <summary>
    /// Styled property to determine if the command also runs for an event another handler marked handled.
    /// </summary>
    public static readonly StyledProperty<bool> HandledEventsTooProperty =
        AvaloniaProperty.Register<EventToCommandBehavior, bool>(nameof(HandledEventsToo), defaultValue: false);

    /// <summary>
    /// Styled property to determine if the event is marked handled after the command ran.
    /// </summary>
    public static readonly StyledProperty<bool> MarkAsHandledProperty =
        AvaloniaProperty.Register<EventToCommandBehavior, bool>(nameof(MarkAsHandled), defaultValue: false);

    private Delegate? eventHandler;
    private System.Reflection.EventInfo? eventInfo;
    private Avalonia.Interactivity.RoutedEvent? routedEvent;

    /// <summary>
    /// Gets or sets the name of the event to listen to.
    /// </summary>
    public string EventName
    {
        get => GetValue(EventNameProperty);
        set => SetValue(EventNameProperty, value);
    }

    /// <summary>
    /// Gets or sets the command to execute when the event is raised.
    /// </summary>
    [Avalonia.Metadata.Content]
    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>
    /// Gets or sets the parameter to pass to the command.
    /// </summary>
    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether to pass the event arguments to the command, instead of
    /// <see cref="CommandParameter"/>. <see cref="EventArgsConverter"/>, when set, comes first.
    /// </summary>
    public bool PassEventArgsToCommand
    {
        get => GetValue(PassEventArgsToCommandProperty);
        set => SetValue(PassEventArgsToCommandProperty, value);
    }

    /// <summary>
    /// Gets or sets the converter that turns the event args into the command parameter, so the view model gets a value
    /// of its own instead of a platform event args type. When set, its result is the parameter, instead of the event
    /// args (<see cref="PassEventArgsToCommand"/>) or <see cref="CommandParameter"/>. It is called with the event args,
    /// <see cref="object"/> as the target type, <see cref="EventArgsConverterParameter"/> and <see cref="CultureInfo.CurrentCulture"/>.
    /// </summary>
    public Avalonia.Data.Converters.IValueConverter? EventArgsConverter
    {
        get => GetValue(EventArgsConverterProperty);
        set => SetValue(EventArgsConverterProperty, value);
    }

    /// <summary>
    /// Gets or sets the parameter passed to <see cref="EventArgsConverter"/>.
    /// </summary>
    public object? EventArgsConverterParameter
    {
        get => GetValue(EventArgsConverterParameterProperty);
        set => SetValue(EventArgsConverterParameterProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the command also runs for an event another handler marked handled, such
    /// as a <c>PointerPressed</c> that a <c>Button</c> handles. The behavior then subscribes through the routed event,
    /// with the routes its CLR event uses (direct and bubble), so the event must be a routed event of the element.
    /// </summary>
    public bool HandledEventsToo
    {
        get => GetValue(HandledEventsTooProperty);
        set => SetValue(HandledEventsTooProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the event is marked handled
    /// (<see cref="Avalonia.Interactivity.RoutedEventArgs.Handled"/>) after the command ran, so the handlers after it do
    /// not run. An event the command did not run for (no command, or <c>CanExecute</c> is <see langword="false"/>) is
    /// left as it is, as are event args without <c>Handled</c>.
    /// </summary>
    public bool MarkAsHandled
    {
        get => GetValue(MarkAsHandledProperty);
        set => SetValue(MarkAsHandledProperty, value);
    }

    /// <inheritdoc/>
    protected override void OnAttached()
    {
        base.OnAttached();
        AttachHandler();
    }

    /// <inheritdoc/>
    protected override void OnDetaching()
    {
        base.OnDetaching();
        DetachHandler();
    }

    /// <inheritdoc/>
    [SuppressMessage("Microsoft.Design", "CA1062:Validate arguments of public methods", MessageId = "1", Justification = "Method should fail with an exception if func is null.")]
    protected override void OnPropertyChanged(
        AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if ((change.Property != EventNameProperty && change.Property != HandledEventsTooProperty) ||
            AssociatedObject is null)
        {
            return;
        }

        DetachHandler();
        AttachHandler();
    }

    [SuppressMessage("Design", "S3011:Make sure this accessibility bypass is safe here", Justification = "Intended.")]
    private void AttachHandler()
    {
        ArgumentNullException.ThrowIfNull(AssociatedObject);

        if (string.IsNullOrEmpty(EventName))
        {
            return;
        }

        if (HandledEventsToo)
        {
            AttachRoutedHandler(AssociatedObject);
            return;
        }

        eventInfo = AssociatedObject
            .GetType()
            .GetEvent(EventName);
        if (eventInfo is null)
        {
            throw new InvalidOperationException($"Event '{EventName}' not found on type '{AssociatedObject.GetType().Name}'");
        }

        // Any handler type, not only one of the (object, EventArgs) shape
        eventHandler = EventHandlerAdapter.Create(eventInfo.EventHandlerType!, OnEventRaised);
        eventInfo.AddEventHandler(AssociatedObject, eventHandler);
    }

    private void AttachRoutedHandler(Avalonia.Interactivity.Interactive element)
    {
        // Only a handler added to the routed event with handledEventsToo gets an event another handler marked handled
        routedEvent = FindRoutedEvent(element.GetType(), EventName)
            ?? throw new InvalidOperationException($"Event '{EventName}' is not a routed event of type '{element.GetType().Name}', which HandledEventsToo needs");

        eventHandler = HandledEventsTooHandlers.Add(element, routedEvent, OnEventRaised);
    }

    private static Avalonia.Interactivity.RoutedEvent? FindRoutedEvent(
        Type type,
        string name)
    {
        // An event is registered for the type that declares it, such as InputElement for PointerPressed
        for (var owner = type; owner is not null; owner = owner.BaseType)
        {
            foreach (var candidate in Avalonia.Interactivity.RoutedEventRegistry.Instance.GetRegistered(owner))
            {
                if (string.Equals(candidate.Name, name, StringComparison.Ordinal))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    private void DetachHandler()
    {
        if (eventHandler is not null && AssociatedObject is not null)
        {
            if (routedEvent is not null)
            {
                AssociatedObject.RemoveHandler(routedEvent, eventHandler);
            }
            else
            {
                eventInfo?.RemoveEventHandler(AssociatedObject, eventHandler);
            }
        }

        // Also after an attach that failed part of the way, so the next attach starts from nothing
        eventHandler = null;
        eventInfo = null;
        routedEvent = null;
    }

    private void OnEventRaised(object? e)
    {
        var command = Command;
        if (command is null)
        {
            return;
        }

        var parameter = GetCommandParameter(e);
        if (!command.CanExecute(parameter))
        {
            return;
        }

        command.Execute(parameter);

        if (MarkAsHandled && e is Avalonia.Interactivity.RoutedEventArgs routedEventArgs)
        {
            routedEventArgs.Handled = true;
        }
    }

    private object? GetCommandParameter(object? e)
    {
        if (EventArgsConverter is { } converter)
        {
            return converter.Convert(e, typeof(object), EventArgsConverterParameter, CultureInfo.CurrentCulture);
        }

        return PassEventArgsToCommand
            ? e
            : CommandParameter;
    }
}