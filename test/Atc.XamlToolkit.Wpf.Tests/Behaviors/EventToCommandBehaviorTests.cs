namespace Atc.XamlToolkit.Wpf.Tests.Behaviors;

public sealed class EventToCommandBehaviorTests
{
    [Fact]
    public void Attach_EventWithEventArgsHandler_ExecutesCommand()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var executed = 0;
            var button = new System.Windows.Controls.Button();
            var behavior = new Atc.XamlToolkit.Behaviors.EventToCommandBehavior
            {
                EventName = nameof(System.Windows.Controls.Button.Click),
                Command = new RelayCommand(() => executed++),
            };

            behavior.Attach(button);

            // Act
            button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));

            // Assert
            Assert.Equal(1, executed);
        });

    [Fact]
    public void Attach_EventWithStructEventArgsHandler_ExecutesCommand()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var executed = 0;
            var button = new System.Windows.Controls.Button();
            var behavior = new Atc.XamlToolkit.Behaviors.EventToCommandBehavior
            {
                EventName = nameof(UIElement.IsEnabledChanged),
                Command = new RelayCommand(() => executed++),
            };

            // Act - IsEnabledChanged is a DependencyPropertyChangedEventHandler, whose event args is a struct
            behavior.Attach(button);
            button.IsEnabled = false;

            // Assert
            Assert.Equal(1, executed);
        });

    [Fact]
    public void Attach_EventWithStructEventArgsHandler_PassesEventArgsToCommand()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            object? received = null;
            var button = new System.Windows.Controls.Button();
            var behavior = new Atc.XamlToolkit.Behaviors.EventToCommandBehavior
            {
                EventName = nameof(FrameworkElement.DataContextChanged),
                Command = new RelayCommand<object>(parameter => received = parameter),
                PassEventArgsToCommand = true,
            };

            behavior.Attach(button);

            // Act
            button.DataContext = "context";

            // Assert
            var eventArgs = Assert.IsType<DependencyPropertyChangedEventArgs>(received);
            Assert.Equal("context", eventArgs.NewValue);
        });

    [Fact]
    public void Detach_EventWithStructEventArgsHandler_StopsExecutingCommand()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var executed = 0;
            var button = new System.Windows.Controls.Button();
            var behavior = new Atc.XamlToolkit.Behaviors.EventToCommandBehavior
            {
                EventName = nameof(UIElement.IsEnabledChanged),
                Command = new RelayCommand(() => executed++),
            };

            behavior.Attach(button);

            // Act
            behavior.Detach();
            button.IsEnabled = false;

            // Assert
            Assert.Equal(0, executed);
        });

    [Theory]
    [InlineData(nameof(System.Windows.Controls.Button.Click))]
    [InlineData(nameof(UIElement.IsEnabledChanged))]
    public void Attach_DerivedBehavior_ExecutesCommand(string eventName)
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var executed = 0;
            var button = new System.Windows.Controls.Button();
            var behavior = new DerivedEventToCommandBehavior
            {
                EventName = eventName,
                Command = new RelayCommand(() => executed++),
            };

            behavior.Attach(button);

            // Act
            button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            button.IsEnabled = false;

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
    [InlineData(nameof(EventShapesElement.ValueReported), 5)]
    [InlineData(nameof(EventShapesElement.Pinged), null)]
    [InlineData(nameof(EventShapesElement.Counted), 7)]
    [InlineData(nameof(EventShapesElement.Named), "name")]
    [InlineData(nameof(EventShapesElement.Asked), "question")]
    public void Attach_EventOfAnyHandlerShape_PassesItsEventArgs(
        string eventName,
        object? value)
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var parameters = new List<object?>();
            var element = new EventShapesElement();
            var behavior = new Atc.XamlToolkit.Behaviors.EventToCommandBehavior
            {
                EventName = eventName,
                Command = new RelayCommand<object?>(parameters.Add),
                PassEventArgsToCommand = true,
            };

            behavior.Attach(element);

            // Act
            element.Signal(eventName, value);

            // Assert
            Assert.Equal([value], parameters);
        });

    /// <summary>
    /// The converter turns the event args into the parameter, before <c>PassEventArgsToCommand</c> and
    /// <c>CommandParameter</c>.
    /// </summary>
    [Fact]
    public void EventArgsConverter_ExecutesCommandWithTheConvertedEventArgs()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var parameters = new List<object?>();
            var converter = new RecordingEventArgsConverter();
            var button = new System.Windows.Controls.Button();
            var behavior = new Atc.XamlToolkit.Behaviors.EventToCommandBehavior
            {
                EventName = nameof(System.Windows.Controls.Button.Click),
                Command = new RelayCommand<object?>(parameters.Add),
                CommandParameter = "parameter",
                PassEventArgsToCommand = true,
                EventArgsConverter = converter,
                EventArgsConverterParameter = "converter parameter",
            };

            behavior.Attach(button);
            var eventArgs = new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent);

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

    [Fact]
    public void Xaml_CommandWrittenAsContent_SetsCommand()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            const string xaml =
                """
                <atc:EventToCommandBehavior
                    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:atc="clr-namespace:Atc.XamlToolkit.Behaviors;assembly=Atc.XamlToolkit.Wpf"
                    EventName="Click">
                    <Binding Path="SaveCommand" />
                </atc:EventToCommandBehavior>
                """;

            // Act
            var behavior = (Atc.XamlToolkit.Behaviors.EventToCommandBehavior)System.Windows.Markup.XamlReader.Parse(xaml);

            // Assert
            var binding = System.Windows.Data.BindingOperations.GetBinding(
                behavior,
                Atc.XamlToolkit.Behaviors.EventToCommandBehavior.CommandProperty);
            Assert.Equal("SaveCommand", binding?.Path.Path);
        });
}