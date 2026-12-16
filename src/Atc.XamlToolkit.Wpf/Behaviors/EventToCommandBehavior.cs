// ReSharper disable UnusedParameter.Local
// ReSharper disable ConditionalAccessQualifierIsNonNullableAccordingToAPIContract
namespace Atc.XamlToolkit.Behaviors;

/// <summary>
/// Behavior that executes a command when a specified event is raised.
/// </summary>
[SuppressMessage("", "MA0015:The expression does not match a parameter", Justification = "OK")]
[System.Windows.Markup.ContentProperty(nameof(Command))]
public class EventToCommandBehavior : Microsoft.Xaml.Behaviors.Behavior<FrameworkElement>
{
    /// <summary>
    /// Dependency property for the event name to listen to.
    /// </summary>
    public static readonly DependencyProperty EventNameProperty =
        DependencyProperty.Register(
            nameof(EventName),
            typeof(string),
            typeof(EventToCommandBehavior),
            new PropertyMetadata(string.Empty, OnSubscriptionChanged));

    /// <summary>
    /// Dependency property for the command to execute.
    /// </summary>
    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(
            nameof(Command),
            typeof(ICommand),
            typeof(EventToCommandBehavior),
            new PropertyMetadata(default(ICommand)));

    /// <summary>
    /// Dependency property for the command parameter.
    /// </summary>
    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(
            nameof(CommandParameter),
            typeof(object),
            typeof(EventToCommandBehavior),
            new PropertyMetadata(default(object)));

    /// <summary>
    /// Dependency property to determine if event arguments should be passed to the command.
    /// </summary>
    public static readonly DependencyProperty PassEventArgsToCommandProperty =
        DependencyProperty.Register(
            nameof(PassEventArgsToCommand),
            typeof(bool),
            typeof(EventToCommandBehavior),
            new PropertyMetadata(BooleanBoxes.FalseBox));

    /// <summary>
    /// Dependency property for the converter of the event args.
    /// </summary>
    public static readonly DependencyProperty EventArgsConverterProperty =
        DependencyProperty.Register(
            nameof(EventArgsConverter),
            typeof(System.Windows.Data.IValueConverter),
            typeof(EventToCommandBehavior),
            new PropertyMetadata(default(System.Windows.Data.IValueConverter)));

    /// <summary>
    /// Dependency property for the parameter of the event args converter.
    /// </summary>
    public static readonly DependencyProperty EventArgsConverterParameterProperty =
        DependencyProperty.Register(
            nameof(EventArgsConverterParameter),
            typeof(object),
            typeof(EventToCommandBehavior),
            new PropertyMetadata(default(object)));

    /// <summary>
    /// Dependency property to determine if the command also runs for an event another handler marked handled.
    /// </summary>
    public static readonly DependencyProperty HandledEventsTooProperty =
        DependencyProperty.Register(
            nameof(HandledEventsToo),
            typeof(bool),
            typeof(EventToCommandBehavior),
            new PropertyMetadata(BooleanBoxes.FalseBox, OnSubscriptionChanged));

    /// <summary>
    /// Dependency property to determine if the event is marked handled after the command ran.
    /// </summary>
    public static readonly DependencyProperty MarkAsHandledProperty =
        DependencyProperty.Register(
            nameof(MarkAsHandled),
            typeof(bool),
            typeof(EventToCommandBehavior),
            new PropertyMetadata(BooleanBoxes.FalseBox));

    private Delegate? eventHandler;
    private System.Reflection.EventInfo? eventInfo;
    private RoutedEvent? routedEvent;

    /// <summary>
    /// Gets or sets the name of the event to listen to.
    /// </summary>
    public string EventName
    {
        get => (string)GetValue(EventNameProperty);
        set => SetValue(EventNameProperty, value);
    }

    /// <summary>
    /// Gets or sets the command to execute when the event is raised.
    /// </summary>
    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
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
        get => (bool)GetValue(PassEventArgsToCommandProperty);
        set => SetValue(PassEventArgsToCommandProperty, value);
    }

    /// <summary>
    /// Gets or sets the converter that turns the event args into the command parameter, so the view model gets a value
    /// of its own instead of a platform event args type. When set, its result is the parameter, instead of the event
    /// args (<see cref="PassEventArgsToCommand"/>) or <see cref="CommandParameter"/>. It is called with the event args,
    /// <see cref="object"/> as the target type, <see cref="EventArgsConverterParameter"/> and <see cref="CultureInfo.CurrentCulture"/>.
    /// </summary>
    public System.Windows.Data.IValueConverter? EventArgsConverter
    {
        get => (System.Windows.Data.IValueConverter?)GetValue(EventArgsConverterProperty);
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
    /// as a <c>MouseLeftButtonDown</c> that a <c>Button</c> handles. The behavior then subscribes through the routed
    /// event (<see cref="UIElement.AddHandler(RoutedEvent, Delegate, bool)"/>), so the event must be a routed event of
    /// the element.
    /// </summary>
    public bool HandledEventsToo
    {
        get => (bool)GetValue(HandledEventsTooProperty);
        set => SetValue(HandledEventsTooProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the event is marked handled (<see cref="RoutedEventArgs.Handled"/>) after
    /// the command ran, so the handlers after it do not run. An event the command did not run for (no command, or
    /// <c>CanExecute</c> is <see langword="false"/>) is left as it is, as are event args without <c>Handled</c>.
    /// </summary>
    public bool MarkAsHandled
    {
        get => (bool)GetValue(MarkAsHandledProperty);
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

    private static void OnSubscriptionChanged(
        DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        if (d is not EventToCommandBehavior behavior || behavior.AssociatedObject is null)
        {
            return;
        }

        behavior.DetachHandler();
        behavior.AttachHandler();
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

        // Any handler type: DependencyPropertyChangedEventHandler, for example, has a struct as its event args
        eventHandler = EventHandlerAdapter.Create(eventInfo.EventHandlerType!, OnEventRaised);
        eventInfo.AddEventHandler(AssociatedObject, eventHandler);
    }

    private void AttachRoutedHandler(FrameworkElement element)
    {
        // Only a handler added to the routed event with handledEventsToo gets an event another handler marked handled
        routedEvent = FindRoutedEvent(element.GetType(), EventName)
            ?? throw new InvalidOperationException($"Event '{EventName}' is not a routed event of type '{element.GetType().Name}', which HandledEventsToo needs");

        // The routed event's own handler type: AddHandler accepts no other
        eventHandler = EventHandlerAdapter.Create(routedEvent.HandlerType, OnEventRaised);
        element.AddHandler(routedEvent, eventHandler, handledEventsToo: true);
    }

    private static RoutedEvent? FindRoutedEvent(
        Type type,
        string name)
    {
        // An event is listed for the type that registered it or added itself as its owner, such as ButtonBase for Click
        for (var owner = type; owner is not null; owner = owner.BaseType)
        {
            var candidates = EventManager.GetRoutedEventsForOwner(owner);
            if (candidates is null)
            {
                continue;
            }

            foreach (var candidate in candidates)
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

        if (MarkAsHandled && e is RoutedEventArgs routedEventArgs)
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