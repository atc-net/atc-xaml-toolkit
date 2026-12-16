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