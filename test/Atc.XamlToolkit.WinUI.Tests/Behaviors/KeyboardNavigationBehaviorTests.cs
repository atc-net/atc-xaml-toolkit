namespace Atc.XamlToolkit.WinUI.Tests.Behaviors;

using VirtualKey = Windows.System.VirtualKey;

[Collection(nameof(XamlWindowGroup))]
public sealed class KeyboardNavigationBehaviorTests(XamlUiThread ui)
{
    private static readonly VirtualKey[] NavigationKeys =
    [
        VirtualKey.Up,
        VirtualKey.Down,
        VirtualKey.Left,
        VirtualKey.Right,
        VirtualKey.Enter,
        VirtualKey.Escape,
        VirtualKey.Tab,
    ];

    [Fact]
    public async Task ShowingTheAssociatedObject_FocusesIt()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var (panel, _, target) = CreateButtonAndTarget(host);

        host.Run(() =>
        {
            var behavior = new KeyboardNavigationBehavior();
            behavior.Attach(target);
        });

        // Act
        await host.ShowAsync(panel);

        // Assert
        Assert.True(await host.WaitUntilAsync(() => target.FocusState != FocusState.Unfocused));
    }

    [Fact]
    public async Task FocusingChildControl_KeepsFocusOnChild()
    {
        // Arrange - focusing the container itself moves the focus to its first child
        using var host = new XamlWindowHost(ui);
        var (container, first, second) = host.Run(() =>
        {
            var firstButton = new Button { Content = "First" };
            var secondButton = new Button { Content = "Second" };
            var panel = new StackPanel();
            panel.Children.Add(firstButton);
            panel.Children.Add(secondButton);
            return (panel, firstButton, secondButton);
        });

        var gotFocus = 0;
        host.Run(() =>
        {
            var behavior = new KeyboardNavigationBehavior();
            behavior.Attach(container);
            second.GotFocus += (_, _) => gotFocus++;
        });

        await host.ShowAsync(container);

        // Act
        host.Run(() => second.Focus(FocusState.Programmatic));
        Assert.True(await host.WaitUntilAsync(() => gotFocus > 0));
        await host.WaitForQueuedWorkAsync();

        // Assert - the bubbling GotFocus of the child must not move focus to the container
        Assert.NotEqual(FocusState.Unfocused, host.Run(() => second.FocusState));
        Assert.Equal(FocusState.Unfocused, host.Run(() => first.FocusState));
    }

    [Theory]
    [InlineData(VirtualKey.Up)]
    [InlineData(VirtualKey.Down)]
    [InlineData(VirtualKey.Left)]
    [InlineData(VirtualKey.Right)]
    [InlineData(VirtualKey.Enter)]
    [InlineData(VirtualKey.Escape)]
    [InlineData(VirtualKey.Tab)]
    public async Task PressingAKey_ExecutesItsCommandWithTheEventArgsAndHandlesTheKey(
        VirtualKey key)
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var commands = NavigationKeys.ToDictionary(x => x, _ => new RecordingCommand());
        var (target, handled) = await ShowTargetAsync(host, behavior =>
        {
            behavior.UpCommand = commands[VirtualKey.Up];
            behavior.DownCommand = commands[VirtualKey.Down];
            behavior.LeftCommand = commands[VirtualKey.Left];
            behavior.RightCommand = commands[VirtualKey.Right];
            behavior.EnterCommand = commands[VirtualKey.Enter];
            behavior.EscapeCommand = commands[VirtualKey.Escape];
            behavior.TabCommand = commands[VirtualKey.Tab];
        });

        // Act
        await host.PressKeyAsync(key);

        // Assert
        var parameter = Assert.IsType<KeyRoutedEventArgs>(Assert.Single(commands[key].Parameters));
        Assert.Equal(key, host.Run(() => parameter.Key));
        Assert.Equal([true], handled);
        Assert.All(commands.Where(x => x.Key != key), x => Assert.Empty(x.Value.Parameters));
        Assert.NotEqual(FocusState.Unfocused, host.Run(() => target.FocusState));
    }

    [Fact]
    public async Task PressingAKeyWithoutACommand_DoesNotHandleIt()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var command = new RecordingCommand();
        var (_, handled) = await ShowTargetAsync(host, behavior => behavior.DownCommand = command);

        // Act - Down, which has a command, shows that keys reach the behavior
        await host.PressKeyAsync(VirtualKey.Up);
        await host.PressKeyAsync(VirtualKey.Down);

        // Assert
        Assert.Equal([false, true], handled);
        Assert.Single(command.Parameters);
    }

    [Fact]
    public async Task CommandCannotExecute_DoesNotExecuteOrHandleIt()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var command = new RecordingCommand { CanExecuteResult = false };
        var other = new RecordingCommand();
        var (_, handled) = await ShowTargetAsync(host, behavior =>
        {
            behavior.UpCommand = command;
            behavior.DownCommand = other;
        });

        // Act - Down, whose command can execute, shows that keys reach the behavior
        await host.PressKeyAsync(VirtualKey.Up);
        await host.PressKeyAsync(VirtualKey.Down);

        // Assert
        Assert.Equal([false, true], handled);
        Assert.Empty(command.Parameters);
        Assert.Single(other.Parameters);
    }

    [Fact]
    public async Task IsEnabledFalse_DoesNotExecuteOrHandleIt()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var command = new RecordingCommand();
        KeyboardNavigationBehavior? attached = null;
        var (_, handled) = await ShowTargetAsync(host, behavior =>
        {
            behavior.UpCommand = command;
            behavior.IsEnabled = false;
            attached = behavior;
        });

        // Act - enabled again, the same key shows that keys reach the behavior
        await host.PressKeyAsync(VirtualKey.Up);
        var executedWhileDisabled = command.Parameters.Count;
        host.Run(() => attached!.IsEnabled = true);
        await host.PressKeyAsync(VirtualKey.Up);

        // Assert
        Assert.Equal([false, true], handled);
        Assert.Equal(0, executedWhileDisabled);
        Assert.Single(command.Parameters);
    }

    [Fact]
    public async Task Detach_StopsHandlingKeys()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var command = new RecordingCommand();
        KeyboardNavigationBehavior? attached = null;
        var (_, handled) = await ShowTargetAsync(host, behavior =>
        {
            behavior.UpCommand = command;
            attached = behavior;
        });

        await host.PressKeyAsync(VirtualKey.Up);

        // Act
        host.Run(() => attached!.Detach());
        await host.PressKeyAsync(VirtualKey.Up);

        // Assert - only the key pressed before the behavior was detached
        Assert.Equal([true, false], handled);
        Assert.Single(command.Parameters);
    }

    [Fact]
    public async Task KeyWithACommand_InAChildThatHandlesKeys_RunsTheCommandBeforeTheChildGetsTheKey()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var command = new RecordingCommand();
        var child = await ShowKeyHandlingChildInBehaviorPanelAsync(host, behavior => behavior.LeftCommand = command);

        // Act
        await host.PressKeyAsync(VirtualKey.Left);

        // Assert - the behavior listens in the tunnelling phase, as on WPF and Avalonia, so it takes the key
        Assert.Single(command.Parameters);
        Assert.Empty(child.Keys);
    }

    [Fact]
    public async Task KeyWithoutACommand_InAChildThatHandlesKeys_GoesOnToTheChild()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var command = new RecordingCommand();
        var child = await ShowKeyHandlingChildInBehaviorPanelAsync(host, behavior => behavior.LeftCommand = command);

        // Act
        await host.PressKeyAsync(VirtualKey.Right);

        // Assert
        Assert.Empty(command.Parameters);
        Assert.Equal([VirtualKey.Right], child.Keys);
    }

    private static (StackPanel Panel, Button Button, ContentControl Target) CreateButtonAndTarget(
        XamlWindowHost host)
        => host.Run(() =>
        {
            var button = new Button { Content = "Button" };

            // A focusable control that handles no keys itself
            var target = new ContentControl { Content = "Target", IsTabStop = true };
            var panel = new StackPanel();
            panel.Children.Add(button);
            panel.Children.Add(target);
            return (panel, button, target);
        });

    /// <summary>
    /// Shows a focused target with the behavior attached, and records for every key down whether
    /// it was handled when it reached the root.
    /// </summary>
    private static async Task<(ContentControl Target, List<bool> Handled)> ShowTargetAsync(
        XamlWindowHost host,
        Action<KeyboardNavigationBehavior> configure)
    {
        var (panel, _, target) = CreateButtonAndTarget(host);
        var handled = new List<bool>();

        host.Run(() =>
        {
            var behavior = new KeyboardNavigationBehavior();
            configure(behavior);
            behavior.Attach(target);
            panel.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler((_, e) => handled.Add(e.Handled)), handledEventsToo: true);
        });

        await host.ShowAsync(panel);
        host.Run(() => target.Focus(FocusState.Programmatic));
        Assert.True(await host.WaitUntilAsync(() => target.FocusState != FocusState.Unfocused));
        return (target, handled);
    }

    /// <summary>
    /// Shows a focused child that handles every key, as a TextBox does with the arrow keys, in a panel
    /// that has the behavior. A TextBox itself needs the control resources, which the test application lacks.
    /// </summary>
    private static async Task<KeyHandlingControl> ShowKeyHandlingChildInBehaviorPanelAsync(
        XamlWindowHost host,
        Action<KeyboardNavigationBehavior> configure)
    {
        var (panel, child) = host.Run(() =>
        {
            var child = new KeyHandlingControl { Content = "Child", IsTabStop = true };
            var panel = new StackPanel();
            panel.Children.Add(child);

            var behavior = new KeyboardNavigationBehavior();
            configure(behavior);
            behavior.Attach(panel);
            return (panel, child);
        });

        await host.ShowAsync(panel);
        host.Run(() => child.Focus(FocusState.Programmatic));
        Assert.True(await host.WaitUntilAsync(() => child.FocusState != FocusState.Unfocused));
        return child;
    }

    private sealed partial class KeyHandlingControl : ContentControl
    {
        public List<VirtualKey> Keys { get; } = [];

        protected override void OnKeyDown(KeyRoutedEventArgs e)
        {
            Keys.Add(e.Key);
            e.Handled = true;
        }
    }
}