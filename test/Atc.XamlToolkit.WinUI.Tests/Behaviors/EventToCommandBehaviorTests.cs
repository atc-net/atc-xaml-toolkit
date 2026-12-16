namespace Atc.XamlToolkit.WinUI.Tests.Behaviors;

[Collection(nameof(XamlWindowGroup))]
public sealed class EventToCommandBehaviorTests(XamlUiThread ui)
{
    [Fact]
    public async Task Attach_ExecutesCommandWithItsParameter_WhenEventIsRaised()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var command = new RecordingCommand();
        var button = await ShowButtonAsync(host);

        host.Run(() =>
        {
            var behavior = new EventToCommandBehavior
            {
                EventName = nameof(Button.Click),
                Command = command,
                CommandParameter = "parameter",
            };

            behavior.Attach(button);
        });

        // Act
        host.Run(() => Click(button));

        // Assert
        Assert.Equal(["parameter"], command.Parameters);
    }

    [Fact]
    public async Task Attach_DerivedBehavior_ExecutesCommand()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var command = new RecordingCommand();
        var button = await ShowButtonAsync(host);

        host.Run(() =>
        {
            var behavior = new DerivedEventToCommandBehavior
            {
                EventName = nameof(Button.Click),
                Command = command,
            };

            behavior.Attach(button);
        });

        // Act
        host.Run(() => Click(button));

        // Assert
        Assert.Single(command.Parameters);
    }

    [Fact]
    public async Task PassEventArgsToCommand_ExecutesCommandWithTheEventArgs()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var command = new RecordingCommand();
        var button = await ShowButtonAsync(host);

        host.Run(() =>
        {
            var behavior = new EventToCommandBehavior
            {
                EventName = nameof(Button.Click),
                Command = command,
                CommandParameter = "parameter",
                PassEventArgsToCommand = true,
            };

            behavior.Attach(button);
        });

        // Act
        host.Run(() => Click(button));

        // Assert
        Assert.IsType<RoutedEventArgs>(Assert.Single(command.Parameters));
    }

    [Fact]
    public async Task CommandCannotExecute_DoesNotExecuteIt()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var command = new RecordingCommand { CanExecuteResult = false };
        var button = await ShowButtonAsync(host);

        host.Run(() =>
        {
            var behavior = new EventToCommandBehavior
            {
                EventName = nameof(Button.Click),
                Command = command,
            };

            behavior.Attach(button);
        });

        // Act
        host.Run(() => Click(button));

        // Assert
        Assert.Empty(command.Parameters);
    }

    [Fact]
    public async Task ChangingEventName_ListensToTheNewEventInstead()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var command = new RecordingCommand();
        var (other, button) = await ShowTwoButtonsAsync(host);
        var behavior = host.Run(() =>
        {
            var created = new EventToCommandBehavior
            {
                EventName = nameof(Button.Click),
                Command = command,
            };

            created.Attach(button);
            return created;
        });

        host.Run(() => other.Focus(FocusState.Programmatic));
        Assert.True(await host.WaitUntilAsync(() => other.FocusState != FocusState.Unfocused));

        // Act
        host.Run(() => behavior.EventName = nameof(UIElement.GotFocus));
        host.Run(() => Click(button));
        var executedOnClick = command.Parameters.Count;
        host.Run(() => button.Focus(FocusState.Programmatic));
        Assert.True(await host.WaitUntilAsync(() => command.Parameters.Count > 0));

        // Assert
        Assert.Equal(0, executedOnClick);
        Assert.Single(command.Parameters);
    }

    [Fact]
    public async Task Detach_StopsExecutingTheCommand()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var command = new RecordingCommand();
        var button = await ShowButtonAsync(host);
        var behavior = host.Run(() =>
        {
            var created = new EventToCommandBehavior
            {
                EventName = nameof(Button.Click),
                Command = command,
            };

            created.Attach(button);
            return created;
        });

        host.Run(() => Click(button));

        // Act
        host.Run(behavior.Detach);
        host.Run(() => Click(button));

        // Assert - only the click before the behavior was detached
        Assert.Single(command.Parameters);
    }

    [Fact]
    public async Task AttachedAgainAfterDetach_ExecutesTheCommandOncePerEvent()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var command = new RecordingCommand();
        var button = await ShowButtonAsync(host);
        var behavior = host.Run(() =>
        {
            var created = new EventToCommandBehavior
            {
                EventName = nameof(Button.Click),
                Command = command,
            };

            created.Attach(button);
            return created;
        });

        // Act
        host.Run(() =>
        {
            behavior.Detach();
            behavior.Attach(button);
            Click(button);
        });

        // Assert
        Assert.Single(command.Parameters);
    }

    /// <summary>
    /// The converter turns the event args into the parameter, before <c>PassEventArgsToCommand</c> and
    /// <c>CommandParameter</c>; WinUI passes a language instead of a culture.
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Fact]
    public async Task EventArgsConverter_ExecutesCommandWithTheConvertedEventArgs()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var command = new RecordingCommand();
        var converter = new RecordingEventArgsConverter();
        var button = await ShowButtonAsync(host);

        host.Run(() =>
        {
            var behavior = new EventToCommandBehavior
            {
                EventName = nameof(Button.Click),
                Command = command,
                CommandParameter = "parameter",
                PassEventArgsToCommand = true,
                EventArgsConverter = converter,
                EventArgsConverterParameter = "converter parameter",
            };

            behavior.Attach(button);
        });

        // Act
        host.Run(() => Click(button));

        // Assert
        Assert.Equal((object?[])["converted"], command.Parameters);
        var call = Assert.Single(converter.Calls);
        Assert.IsType<RoutedEventArgs>(call.Value);
        Assert.Equal(typeof(object), call.TargetType);
        Assert.Equal("converter parameter", call.Parameter);
        Assert.Equal(System.Globalization.CultureInfo.CurrentCulture.Name, call.Language);
    }

    /// <summary>
    /// An event whose handler has one parameter passes it as the event args.
    /// </summary>
    [Fact]
    public void Attach_EventWithOneParameter_PassesItAsTheEventArgs()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var command = new RecordingCommand();
        var control = host.Run(() => new EventShapesControl());

        host.Run(() =>
        {
            var behavior = new EventToCommandBehavior
            {
                EventName = nameof(EventShapesControl.ValueReported),
                Command = command,
                PassEventArgsToCommand = true,
            };

            behavior.Attach(control);
        });

        // Act
        host.Run(() => control.Signal(nameof(EventShapesControl.ValueReported), 5));

        // Assert
        Assert.Equal((object?[])[5], command.Parameters);
    }

    [Fact]
    public async Task Attach_UnknownEventName_ThrowsInvalidOperationException()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var button = await ShowButtonAsync(host);

        // Act
        var exception = host.Run(() => Record.Exception(() =>
        {
            var behavior = new EventToCommandBehavior
            {
                EventName = "NoSuchEvent",
                Command = new RecordingCommand(),
            };

            behavior.Attach(button);
        }));

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
    }

    private static async Task<Button> ShowButtonAsync(XamlWindowHost host)
    {
        var button = host.Run(() => new Button { Content = "Button" });
        await host.ShowAsync(button);
        return button;
    }

    private static async Task<(Button Other, Button Button)> ShowTwoButtonsAsync(
        XamlWindowHost host)
    {
        var (panel, other, button) = host.Run(() =>
        {
            var first = new Button { Content = "Other" };
            var second = new Button { Content = "Button" };
            var stackPanel = new StackPanel();
            stackPanel.Children.Add(first);
            stackPanel.Children.Add(second);
            return (stackPanel, first, second);
        });

        await host.ShowAsync(panel);
        return (other, button);
    }

    /// <summary>
    /// Raises Click as a click by the user does.
    /// </summary>
    private static void Click(Button button)
        => new ButtonAutomationPeer(button).Invoke();

    [Fact]
    public void Command_IsTheContentProperty()
    {
        // Act
        var attribute = (Microsoft.UI.Xaml.Markup.ContentPropertyAttribute?)Attribute.GetCustomAttribute(
            typeof(EventToCommandBehavior),
            typeof(Microsoft.UI.Xaml.Markup.ContentPropertyAttribute));

        // Assert
        Assert.Equal(nameof(EventToCommandBehavior.Command), attribute?.Name);
    }
}