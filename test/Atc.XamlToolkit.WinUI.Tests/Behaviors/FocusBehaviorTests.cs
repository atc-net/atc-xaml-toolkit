namespace Atc.XamlToolkit.WinUI.Tests.Behaviors;

/// <summary>
/// SelectAllOnFocus is not tested: it needs a TextBox, which cannot be loaded without an
/// Application, and the test process has none.
/// </summary>
/// <param name="ui">The UI thread with XAML that the test windows open on.</param>
[Collection(nameof(XamlWindowGroup))]
public sealed class FocusBehaviorTests(XamlUiThread ui)
{
    [Fact]
    public async Task HasInitialFocus_FocusesTheElementWhenItIsLoaded()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var (panel, _, target) = CreateTwoButtons(host);

        host.Run(() =>
        {
            var behavior = new FocusBehavior { HasInitialFocus = true };
            behavior.Attach(target);
        });

        // Act
        await host.ShowAsync(panel);

        // Assert
        Assert.True(await host.WaitUntilAsync(() => IsFocused(target)));
    }

    [Fact]
    public async Task IsFocusedSetToTrue_FocusesTheElement()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var (panel, other, target) = CreateTwoButtons(host);
        var behavior = Attach(host, target);
        await ShowWithFocusOnAsync(host, panel, other);

        // Act
        host.Run(() => behavior.IsFocused = true);

        // Assert
        Assert.True(await host.WaitUntilAsync(() => IsFocused(target)));
    }

    [Fact]
    public async Task GettingAndLosingFocus_UpdatesIsFocused()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var (panel, other, target) = CreateTwoButtons(host);
        var behavior = Attach(host, target);
        await ShowWithFocusOnAsync(host, panel, other);

        // Act & Assert
        host.Run(() => target.Focus(FocusState.Programmatic));
        Assert.True(await host.WaitUntilAsync(() => behavior.IsFocused));

        host.Run(() => other.Focus(FocusState.Programmatic));
        Assert.True(await host.WaitUntilAsync(() => !behavior.IsFocused));
    }

    [Fact]
    public async Task FocusTrigger_FocusesTheElement()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var (panel, other, target) = CreateTwoButtons(host);
        var behavior = Attach(host, target);
        await ShowWithFocusOnAsync(host, panel, other);

        // Act
        host.Run(() => behavior.FocusTrigger = new object());

        // Assert
        Assert.True(await host.WaitUntilAsync(() => IsFocused(target)));
    }

    [Fact]
    public async Task FocusTrigger_FocusesAgain_WhenSetToTheSameValueAfterNull()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var (panel, other, target) = CreateTwoButtons(host);
        var behavior = Attach(host, target);
        var trigger = new object();
        await ShowWithFocusOnAsync(host, panel, other);

        host.Run(() => behavior.FocusTrigger = trigger);
        Assert.True(await host.WaitUntilAsync(() => IsFocused(target)));
        await FocusAsync(host, other);

        // Act
        host.Run(() =>
        {
            behavior.FocusTrigger = null;
            behavior.FocusTrigger = trigger;
        });

        // Assert
        Assert.True(await host.WaitUntilAsync(() => IsFocused(target)));
    }

    [Fact]
    public async Task DetachingBeforeDeferredFocusRuns_DoesNotFocusTheElement()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var (panel, other, target) = CreateTwoButtons(host);
        var behavior = Attach(host, target);
        await ShowWithFocusOnAsync(host, panel, other);

        // Act - the focus request is queued, and the behavior is detached before it runs
        host.Run(() =>
        {
            behavior.FocusTrigger = new object();
            behavior.Detach();
        });

        await host.WaitForQueuedWorkAsync();

        // Assert
        Assert.False(host.Run(() => IsFocused(target)));
        Assert.True(host.Run(() => IsFocused(other)));
    }

    private static (StackPanel Panel, Button Other, Button Target) CreateTwoButtons(
        XamlWindowHost host)
        => host.Run(() =>
        {
            var other = new Button { Content = "Other" };
            var target = new Button { Content = "Target" };
            var panel = new StackPanel();
            panel.Children.Add(other);
            panel.Children.Add(target);
            return (panel, other, target);
        });

    private static FocusBehavior Attach(
        XamlWindowHost host,
        Button target)
        => host.Run(() =>
        {
            var behavior = new FocusBehavior();
            behavior.Attach(target);
            return behavior;
        });

    private static async Task ShowWithFocusOnAsync(
        XamlWindowHost host,
        StackPanel panel,
        Button focused)
    {
        await host.ShowAsync(panel);
        await FocusAsync(host, focused);
    }

    private static async Task FocusAsync(
        XamlWindowHost host,
        Button button)
    {
        host.Run(() => button.Focus(FocusState.Programmatic));
        Assert.True(await host.WaitUntilAsync(() => IsFocused(button)));
        await host.WaitForQueuedWorkAsync();
    }

    private static bool IsFocused(Control control)
        => control.FocusState != FocusState.Unfocused;
}