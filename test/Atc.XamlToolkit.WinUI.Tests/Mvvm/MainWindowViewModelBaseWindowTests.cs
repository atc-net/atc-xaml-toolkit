namespace Atc.XamlToolkit.WinUI.Tests.Mvvm;

using VirtualKey = Windows.System.VirtualKey;

[Collection(nameof(XamlWindowGroup))]
public sealed class MainWindowViewModelBaseWindowTests(XamlUiThread ui)
{
    [Fact]
    public async Task OnLoaded_ContentLargerThanTheWorkArea_MaximizesTheWindow()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var sut = new TestMainWindowViewModelBase();
        await host.ShowAsync(host.Run(() => new Grid { Width = 100_000, Height = 50 }));

        // Act
        host.Run(() => sut.OnLoaded(host.Window, new RoutedEventArgs()));

        // Assert
        Assert.Equal(OverlappedPresenterState.Maximized, host.Run(() => GetState(host.Window)));
    }

    [Fact]
    public async Task OnLoaded_ContentSmallerThanTheWorkArea_LeavesTheWindowAsItIs()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var sut = new TestMainWindowViewModelBase();
        await host.ShowAsync(host.Run(() => new Grid { Width = 100, Height = 50 }));

        // Act
        host.Run(() => sut.OnLoaded(host.Window, new RoutedEventArgs()));

        // Assert
        Assert.Equal(OverlappedPresenterState.Restored, host.Run(() => GetState(host.Window)));
    }

    [Fact]
    public async Task OnLoaded_Overridden_IsCalledAndStillMaximizesThroughTheBase()
    {
        // Arrange - called through the interface, as the code-behind of a window does
        using var host = new XamlWindowHost(ui);
        var viewModel = new LifecycleMainWindowViewModel();
        IMainWindowViewModelBase sut = viewModel;
        await host.ShowAsync(host.Run(() => new Grid { Width = 100_000, Height = 50 }));

        // Act
        host.Run(() => sut.OnLoaded(host.Window, new RoutedEventArgs()));

        // Assert
        Assert.Equal([nameof(IMainWindowViewModelBase.OnLoaded)], host.Run(() => viewModel.Calls.ToList()));
        Assert.Equal(OverlappedPresenterState.Maximized, host.Run(() => GetState(host.Window)));
    }

    [Fact]
    public async Task OnLoaded_ContentLargerThanTheWorkAreaOnlyInPhysicalPixels_MaximizesTheWindow()
    {
        // Arrange - the content is narrower than the work area in device-independent pixels,
        // which the work area is not measured in
        using var host = new XamlWindowHost(ui);
        var sut = new TestMainWindowViewModelBase();
        var probe = host.Run(() => new Grid());
        await host.ShowAsync(probe);
        var (scale, workAreaWidth) = host.Run(() => (probe.XamlRoot.RasterizationScale, GetWorkArea(host.Window).Width));
        Assert.SkipWhen(scale <= 1, "The display is not scaled, so device-independent and physical pixels are the same.");

        await host.ShowAsync(host.Run(() => new Grid { Width = System.Math.Ceiling(workAreaWidth / scale), Height = 50 }));

        // Act
        host.Run(() => sut.OnLoaded(host.Window, new RoutedEventArgs()));

        // Assert
        Assert.Equal(OverlappedPresenterState.Maximized, host.Run(() => GetState(host.Window)));
    }

    [Fact]
    public async Task OnKeyDown_F11_MaximizesAndRestoresTheWindowAndHandlesTheKey()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var sut = new TestMainWindowViewModelBase();
        var handled = await ShowWithKeyDownAsync(host, (window, e) => sut.OnKeyDown(window, e));

        // Act
        await host.PressKeyAsync(VirtualKey.F11);
        var afterFirst = host.Run(() => GetState(host.Window));
        await host.PressKeyAsync(VirtualKey.F11);
        var afterSecond = host.Run(() => GetState(host.Window));

        // Assert
        Assert.Equal(OverlappedPresenterState.Maximized, afterFirst);
        Assert.Equal(OverlappedPresenterState.Restored, afterSecond);
        Assert.Equal([true, true], handled);
    }

    [Fact]
    public async Task OnKeyDown_OtherKey_DoesNotHandleIt()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var sut = new TestMainWindowViewModelBase();
        var handled = await ShowWithKeyDownAsync(host, (window, e) => sut.OnKeyDown(window, e));

        // Act - F11 afterwards shows that keys reach the view model
        await host.PressKeyAsync(VirtualKey.Enter);
        var afterEnter = host.Run(() => GetState(host.Window));
        await host.PressKeyAsync(VirtualKey.F11);

        // Assert
        Assert.Equal(OverlappedPresenterState.Restored, afterEnter);
        Assert.Equal([false, true], handled);
    }

    [Fact]
    public async Task OnKeyDown_F11WithAnElementAsSender_DoesNotHandleIt()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var sut = new TestMainWindowViewModelBase();
        var handled = await ShowWithKeyDownAsync(host, (_, e) => sut.OnKeyDown(host.Window.Content, e));

        // Act
        await host.PressKeyAsync(VirtualKey.F11);

        // Assert - only a Window can be maximized, so the key is left to others
        Assert.Equal(OverlappedPresenterState.Restored, host.Run(() => GetState(host.Window)));
        Assert.Equal([false], handled);
    }

    [Fact]
    public async Task OnKeyDown_Overridden_HandlesTheShortcutOfTheDerivedViewModelAndKeepsF11()
    {
        // Arrange - called through the interface, as the code-behind of a window does
        using var host = new XamlWindowHost(ui);
        var viewModel = new ShortcutMainWindowViewModel();
        IMainWindowViewModelBase sut = viewModel;
        var handled = await ShowWithKeyDownAsync(host, (window, e) => sut.OnKeyDown(window, e));

        // Act
        await host.PressKeyAsync(VirtualKey.F5);
        var afterF5 = host.Run(() => GetState(host.Window));
        await host.PressKeyAsync(VirtualKey.F11);

        // Assert
        Assert.Equal(1, viewModel.RefreshCount);
        Assert.Equal(OverlappedPresenterState.Restored, afterF5);
        Assert.Equal(OverlappedPresenterState.Maximized, host.Run(() => GetState(host.Window)));
        Assert.Equal([true, true], handled);
    }

    [Fact]
    public async Task OnKeyUp_Overridden_IsCalled()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var viewModel = new ShortcutMainWindowViewModel();
        IMainWindowViewModelBase sut = viewModel;
        await ShowWithKeyDownAsync(
            host,
            static (_, _) => { },
            (window, e) => sut.OnKeyUp(window, e));

        // Act
        await host.PressKeyAsync(VirtualKey.F5);

        // Assert
        Assert.Equal([VirtualKey.F5], host.Run(() => viewModel.KeysUp.ToList()));
    }

    private static OverlappedPresenterState GetState(Window window)
        => ((OverlappedPresenter)window.AppWindow.Presenter).State;

    private static Windows.Graphics.RectInt32 GetWorkArea(Window window)
        => DisplayArea.GetFromWindowId(window.AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;

    /// <summary>
    /// Shows a focused element that passes its key downs (and key ups) and the window to
    /// onKeyDown (and onKeyUp), as the KeyDown and KeyUp handlers of a main window do, and records
    /// whether each key down was handled.
    /// </summary>
    private static async Task<List<bool>> ShowWithKeyDownAsync(
        XamlWindowHost host,
        Action<Window, KeyRoutedEventArgs> onKeyDown,
        Action<Window, KeyRoutedEventArgs>? onKeyUp = null)
    {
        var handled = new List<bool>();
        var content = host.Run(() =>
        {
            var element = new ContentControl { Content = "Content", IsTabStop = true };
            element.KeyDown += (_, e) =>
            {
                onKeyDown(host.Window, e);
                handled.Add(e.Handled);
            };

            if (onKeyUp is not null)
            {
                element.KeyUp += (_, e) => onKeyUp(host.Window, e);
            }

            return element;
        });

        await host.ShowAsync(content);
        host.Run(() => content.Focus(FocusState.Programmatic));
        Assert.True(await host.WaitUntilAsync(() => content.FocusState != FocusState.Unfocused));
        return handled;
    }
}