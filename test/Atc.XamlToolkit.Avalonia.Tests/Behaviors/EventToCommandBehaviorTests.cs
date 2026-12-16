namespace Atc.XamlToolkit.Avalonia.Tests.Behaviors;

public sealed class EventToCommandBehaviorTests
{
    [Fact]
    public void Attach_ExecutesCommand_WhenEventIsRaised()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var executed = 0;
            var button = new global::Avalonia.Controls.Button();
            var behavior = new Atc.XamlToolkit.Behaviors.EventToCommandBehavior
            {
                EventName = nameof(global::Avalonia.Controls.Button.Click),
                Command = new RelayCommand(() => executed++),
            };

            behavior.Attach(button);

            // Act
            button.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(global::Avalonia.Controls.Button.ClickEvent));

            // Assert
            Assert.Equal(1, executed);
        });

    [Fact]
    public void Attach_DerivedBehavior_ExecutesCommand()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var executed = 0;
            var button = new global::Avalonia.Controls.Button();
            var behavior = new DerivedEventToCommandBehavior
            {
                EventName = nameof(global::Avalonia.Controls.Button.Click),
                Command = new RelayCommand(() => executed++),
            };

            behavior.Attach(button);

            // Act
            button.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(global::Avalonia.Controls.Button.ClickEvent));

            // Assert
            Assert.Equal(1, executed);
        });

    /// <summary>
    /// An event of any handler shape attaches, and passes its event args: the second parameter of the handler, or its
    /// only one.
    /// </summary>
    /// <param name="eventName">The name of the event.</param>
    /// <param name="value">The value the event is raised with.</param>
    [Theory]
    [InlineData(nameof(EventShapesControl.ValueReported), 5)]
    [InlineData(nameof(EventShapesControl.Pinged), null)]
    [InlineData(nameof(EventShapesControl.Counted), 7)]
    [InlineData(nameof(EventShapesControl.Named), "name")]
    [InlineData(nameof(EventShapesControl.Asked), "question")]
    public void Attach_EventOfAnyHandlerShape_PassesItsEventArgs(
        string eventName,
        object? value)
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var parameters = new List<object?>();
            var control = new EventShapesControl();
            var behavior = new Atc.XamlToolkit.Behaviors.EventToCommandBehavior
            {
                EventName = eventName,
                Command = new RelayCommand<object?>(parameters.Add),
                PassEventArgsToCommand = true,
            };

            behavior.Attach(control);

            // Act
            control.Signal(eventName, value);

            // Assert
            Assert.Equal([value], parameters);
        });

    [Fact]
    public void Detach_EventWithStructEventArgs_StopsExecutingCommand()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var executed = 0;
            var control = new EventShapesControl();
            var behavior = new Atc.XamlToolkit.Behaviors.EventToCommandBehavior
            {
                EventName = nameof(EventShapesControl.Counted),
                Command = new RelayCommand(() => executed++),
            };

            behavior.Attach(control);

            // Act
            behavior.Detach();
            control.Signal(nameof(EventShapesControl.Counted), 1);

            // Assert
            Assert.Equal(0, executed);
        });

    /// <summary>
    /// The converter turns the event args into the parameter, before <c>PassEventArgsToCommand</c> and
    /// <c>CommandParameter</c>.
    /// </summary>
    [Fact]
    public void EventArgsConverter_ExecutesCommandWithTheConvertedEventArgs()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var parameters = new List<object?>();
            var converter = new RecordingEventArgsConverter();
            var button = new global::Avalonia.Controls.Button();
            var behavior = new Atc.XamlToolkit.Behaviors.EventToCommandBehavior
            {
                EventName = nameof(global::Avalonia.Controls.Button.Click),
                Command = new RelayCommand<object?>(parameters.Add),
                CommandParameter = "parameter",
                PassEventArgsToCommand = true,
                EventArgsConverter = converter,
                EventArgsConverterParameter = "converter parameter",
            };

            behavior.Attach(button);
            var eventArgs = new global::Avalonia.Interactivity.RoutedEventArgs(global::Avalonia.Controls.Button.ClickEvent);

            // Act
            button.RaiseEvent(eventArgs);

            // Assert
            Assert.Equal(["converted"], parameters);
            var call = Assert.Single(converter.Calls);
            Assert.Same(eventArgs, call.Value);
            Assert.Equal(typeof(object), call.TargetType);
            Assert.Equal("converter parameter", call.Parameter);
            Assert.Equal(System.Globalization.CultureInfo.CurrentCulture, call.Culture);
        });

    /// <summary>
    /// The test project compiles no XAML, so the attribute the Avalonia XAML compiler reads is checked instead.
    /// </summary>
    /// <summary>
    /// With HandledEventsToo the command also runs for an event another handler marked handled, and only then.
    /// </summary>
    /// <param name="handledEventsToo">The value of HandledEventsToo.</param>
    /// <param name="expected">The number of times the command runs.</param>
    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public void HandledEventsToo_EventAnotherHandlerMarkedHandled_ExecutesCommandOnlyWhenSet(
        bool handledEventsToo,
        int expected)
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var executed = 0;
            var button = new global::Avalonia.Controls.Button();
            button.AddHandler(global::Avalonia.Controls.Button.ClickEvent, (_, e) => e.Handled = true);
            var behavior = new Atc.XamlToolkit.Behaviors.EventToCommandBehavior
            {
                EventName = nameof(global::Avalonia.Controls.Button.Click),
                Command = new RelayCommand(() => executed++),
                HandledEventsToo = handledEventsToo,
            };

            behavior.Attach(button);

            // Act
            button.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(global::Avalonia.Controls.Button.ClickEvent));

            // Assert
            Assert.Equal(expected, executed);
        });

    /// <summary>
    /// KeyDown tunnels and bubbles. The behavior listens on the routes of the CLR event, direct and bubble, so the
    /// command runs once per event, not once per route; and KeyDown is registered for InputElement, a base type.
    /// </summary>
    [Fact]
    public void HandledEventsToo_EventThatTunnelsAndBubbles_ExecutesCommandOnce()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var executed = 0;
            var button = new global::Avalonia.Controls.Button();
            button.AddHandler(InputElement.KeyDownEvent, (_, e) => e.Handled = true);
            var behavior = new Atc.XamlToolkit.Behaviors.EventToCommandBehavior
            {
                EventName = nameof(InputElement.KeyDown),
                Command = new RelayCommand(() => executed++),
                HandledEventsToo = true,
            };

            behavior.Attach(button);

            // Act
            button.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.A });

            // Assert
            Assert.Equal(1, executed);
        });

    [Fact]
    public void HandledEventsToo_EventThatIsNotRouted_ThrowsInvalidOperationException()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var control = new EventShapesControl();
            var behavior = new Atc.XamlToolkit.Behaviors.EventToCommandBehavior
            {
                EventName = nameof(EventShapesControl.Counted),
                Command = new RelayCommand(() => { }),
                HandledEventsToo = true,
            };

            // Act
            var exception = Record.Exception(() => behavior.Attach(control));

            // Assert
            Assert.IsType<InvalidOperationException>(exception);
        });

    [Fact]
    public void Detach_HandledEventsToo_StopsExecutingCommand()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var executed = 0;
            var button = new global::Avalonia.Controls.Button();
            var behavior = new Atc.XamlToolkit.Behaviors.EventToCommandBehavior
            {
                EventName = nameof(global::Avalonia.Controls.Button.Click),
                Command = new RelayCommand(() => executed++),
                HandledEventsToo = true,
            };

            behavior.Attach(button);

            // Act
            behavior.Detach();
            button.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(global::Avalonia.Controls.Button.ClickEvent));

            // Assert
            Assert.Equal(0, executed);
        });

    /// <summary>
    /// Changing HandledEventsToo while attached moves the handler between the CLR event and the routed event, so the
    /// command runs once per event, for a handled event only with HandledEventsToo.
    /// </summary>
    [Fact]
    public void HandledEventsToo_ChangedWhileAttached_MovesTheHandler()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var executed = 0;
            var markHandled = false;
            var button = new global::Avalonia.Controls.Button();
            button.AddHandler(global::Avalonia.Controls.Button.ClickEvent, (_, e) => e.Handled = markHandled);
            var behavior = new Atc.XamlToolkit.Behaviors.EventToCommandBehavior
            {
                EventName = nameof(global::Avalonia.Controls.Button.Click),
                Command = new RelayCommand(() => executed++),
            };

            behavior.Attach(button);

            // Act & Assert
            behavior.HandledEventsToo = true;
            RaiseClick(button);
            Assert.Equal(1, executed);

            markHandled = true;
            RaiseClick(button);
            Assert.Equal(2, executed);

            behavior.HandledEventsToo = false;
            RaiseClick(button);
            Assert.Equal(2, executed);
        });

    /// <summary>
    /// MarkAsHandled marks the event handled after the command ran, and only then.
    /// </summary>
    /// <param name="markAsHandled">The value of MarkAsHandled.</param>
    /// <param name="canExecute">What CanExecute of the command returns.</param>
    /// <param name="expected">Whether the event is handled afterwards.</param>
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    public void MarkAsHandled_MarksTheEventHandledOnlyWhenTheCommandRan(
        bool markAsHandled,
        bool canExecute,
        bool expected)
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var button = new global::Avalonia.Controls.Button();
            var behavior = new Atc.XamlToolkit.Behaviors.EventToCommandBehavior
            {
                EventName = nameof(global::Avalonia.Controls.Button.Click),
                Command = new RelayCommand(() => { }, () => canExecute),
                MarkAsHandled = markAsHandled,
            };

            behavior.Attach(button);
            var eventArgs = new global::Avalonia.Interactivity.RoutedEventArgs(global::Avalonia.Controls.Button.ClickEvent);

            // Act
            button.RaiseEvent(eventArgs);

            // Assert
            Assert.Equal(expected, eventArgs.Handled);
        });

    /// <summary>
    /// An exception from the command surfaces as it is, as through the CLR event, not wrapped in a
    /// TargetInvocationException.
    /// </summary>
    /// <param name="handledEventsToo">The value of HandledEventsToo.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CommandThrows_TheExceptionSurfacesUnwrapped(
        bool handledEventsToo)
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var button = new global::Avalonia.Controls.Button();
            var behavior = new Atc.XamlToolkit.Behaviors.EventToCommandBehavior
            {
                EventName = nameof(global::Avalonia.Controls.Button.Click),
                Command = new RelayCommand(() => throw new InvalidOperationException("command")),
                HandledEventsToo = handledEventsToo,
            };

            behavior.Attach(button);

            // Act
            var exception = Record.Exception(() => RaiseClick(button));

            // Assert
            Assert.IsType<InvalidOperationException>(exception);
        });

    private static void RaiseClick(global::Avalonia.Controls.Button button)
        => button.RaiseEvent(new global::Avalonia.Interactivity.RoutedEventArgs(global::Avalonia.Controls.Button.ClickEvent));

    [Fact]
    public void Command_IsTheContentProperty()
    {
        // Act
        var property = typeof(Atc.XamlToolkit.Behaviors.EventToCommandBehavior)
            .GetProperty(nameof(Atc.XamlToolkit.Behaviors.EventToCommandBehavior.Command));

        // Assert
        Assert.NotNull(property);
        Assert.True(Attribute.IsDefined(property, typeof(global::Avalonia.Metadata.ContentAttribute)));
    }
}