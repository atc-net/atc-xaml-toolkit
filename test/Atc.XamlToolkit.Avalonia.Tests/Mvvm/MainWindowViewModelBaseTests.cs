namespace Atc.XamlToolkit.Avalonia.Tests.Mvvm;

public sealed class MainWindowViewModelBaseTests
{
    [Theory]
    [InlineData(true, true, null)]
    [InlineData(true, true, "")]
    [InlineData(true, false, "IsBoolProperty")]
    [InlineData(true, false, "IsBoolPropertyWithExpression")]
    [InlineData(true, false, "IsEnabled")]
    [InlineData(true, false, "IsVisible")]
    [InlineData(true, false, "IsBusy")]
    [InlineData(true, false, "IsDirty")]
    [InlineData(true, false, "IsSelected")]
    [InlineData(true, false, "WindowState")]
    [SuppressMessage("Design", "CA1030:Use events where appropriate", Justification = "OK.")]
    public void RaisePropertyChanged(
        bool expected,
        bool expectedAsEmpty,
        string? propertyName)
    {
        // Arrange
        var sut = new TestMainWindowViewModelBase();
        var actual = false;
        sut.PropertyChanged += (_, e) =>
        {
            actual = TestHelper.HandlePropertyChangedEventArgs(e, expectedAsEmpty, propertyName!);
        };

        // Act
        sut.RaisePropertyChanged(propertyName);

        // Assert
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(1.0, 0.5, global::Avalonia.Controls.WindowState.Normal)]
    [InlineData(1.0, 1.0, global::Avalonia.Controls.WindowState.Maximized)]
    [InlineData(1.5, 0.5, global::Avalonia.Controls.WindowState.Normal)]
    [InlineData(1.5, 1.0, global::Avalonia.Controls.WindowState.Maximized)]
    public void OnLoaded_MaximizesWindow_WhenItCoversTheWorkingAreaInPixels(
        double renderScaling,
        double fractionOfWorkingAreaWidth,
        global::Avalonia.Controls.WindowState expected)
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var window = new global::Avalonia.Controls.Window();
            window.Show();

            try
            {
                HeadlessTestApplication.Lifetime.MainWindow.Returns(window);

                // The working area is in physical pixels, the size of the window in device-independent pixels
                var workingArea = window.Screens.Primary!.WorkingArea;
                global::Avalonia.Headless.HeadlessWindowExtensions.SetRenderScaling(window, renderScaling);
                window.Width = workingArea.Width * fractionOfWorkingAreaWidth / renderScaling;
                window.Height = 100;
                HeadlessRunner.PumpDispatcher();

                var sut = new TestMainWindowViewModelBase();

                // Act
                sut.OnLoaded(window, EventArgs.Empty);

                // Assert
                Assert.Equal(expected, sut.WindowState);
            }
            finally
            {
                HeadlessTestApplication.Lifetime.MainWindow.Returns((global::Avalonia.Controls.Window?)null);
                window.Close();
            }
        });

    [Fact]
    public void OnLoaded_Overridden_IsCalled()
    {
        // Arrange - called through the interface, as the code-behind of a window does
        var viewModel = new LifecycleMainWindowViewModel();
        IMainWindowViewModelBase sut = viewModel;

        // Act
        sut.OnLoaded(this, EventArgs.Empty);

        // Assert
        Assert.Equal([nameof(IMainWindowViewModelBase.OnLoaded)], viewModel.Calls);
    }

    [Theory]
    [InlineData(ApplicationScenario.AnotherWindowCloses, false)]
    [InlineData(ApplicationScenario.TheMainWindowCloses, true)]
    [InlineData(ApplicationScenario.TheMainWindowsCloseIsCancelled, false)]
    [InlineData(ApplicationScenario.AWindowClosesWithoutAMainWindow, true)]
    [InlineData(ApplicationScenario.TheExitCommandRuns, true)]
    public void OnClosing_ShutsTheApplicationDown_OnlyForTheMainWindowOrTheExitCommand(
        ApplicationScenario scenario,
        bool expectedShutDown)
        => HeadlessRunner.Run(() =>
        {
            // Arrange - called through the interface, as the code-behind of a window does
            var viewModel = new LifecycleMainWindowViewModel();
            IMainWindowViewModelBase sut = viewModel;
            var mainWindow = new global::Avalonia.Controls.Window();
            var otherWindow = new global::Avalonia.Controls.Window();
            var lifetime = HeadlessTestApplication.Lifetime;
            lifetime.ClearReceivedCalls();
            lifetime.MainWindow.Returns(
                scenario == ApplicationScenario.AWindowClosesWithoutAMainWindow
                    ? null
                    : mainWindow);

            try
            {
                // Act
                switch (scenario)
                {
                    case ApplicationScenario.AnotherWindowCloses:
                        sut.OnClosing(otherWindow, new CancelEventArgs());
                        break;
                    case ApplicationScenario.TheMainWindowCloses:
                        sut.OnClosing(mainWindow, new CancelEventArgs());
                        break;
                    case ApplicationScenario.TheMainWindowsCloseIsCancelled:
                        sut.OnClosing(mainWindow, new CancelEventArgs(cancel: true));
                        break;
                    case ApplicationScenario.AWindowClosesWithoutAMainWindow:
                        sut.OnClosing(otherWindow, new CancelEventArgs());
                        break;
                    case ApplicationScenario.TheExitCommandRuns:
                        sut.ApplicationExitCommand.Execute(parameter: null);
                        break;
                    default:
                        throw new InvalidOperationException($"Unknown scenario: {scenario}");
                }

                // Assert
                Assert.Equal([nameof(IMainWindowViewModelBase.OnClosing)], viewModel.Calls);

                if (expectedShutDown)
                {
                    lifetime.Received(1).TryShutdown(LifecycleMainWindowViewModel.ExitCode);
                }
                else
                {
                    lifetime.DidNotReceiveWithAnyArgs().TryShutdown(default);
                }
            }
            finally
            {
                lifetime.MainWindow.Returns((global::Avalonia.Controls.Window?)null);
            }
        });

    [Fact]
    public void OnKeyDown_Overridden_HandlesTheShortcutOfTheDerivedViewModel()
    {
        // Arrange - called through the interface, as the code-behind of a window does
        var viewModel = new ShortcutMainWindowViewModel();
        IMainWindowViewModelBase sut = viewModel;
        var e = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.F5 };

        // Act
        sut.OnKeyDown(this, e);

        // Assert
        Assert.Equal(1, viewModel.RefreshCount);
        Assert.True(e.Handled);
        Assert.Equal(global::Avalonia.Controls.WindowState.Normal, viewModel.WindowState);
    }

    [Fact]
    public void OnKeyDown_Overridden_StillTogglesF11ThroughTheBase()
    {
        // Arrange
        var viewModel = new ShortcutMainWindowViewModel();
        IMainWindowViewModelBase sut = viewModel;
        var e = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.F11 };

        // Act
        sut.OnKeyDown(this, e);

        // Assert
        Assert.Equal(global::Avalonia.Controls.WindowState.Maximized, viewModel.WindowState);
        Assert.True(e.Handled);
        Assert.Equal(0, viewModel.RefreshCount);
    }

    [Fact]
    public void OnKeyUp_Overridden_IsCalled()
    {
        // Arrange
        var viewModel = new ShortcutMainWindowViewModel();
        IMainWindowViewModelBase sut = viewModel;

        // Act
        sut.OnKeyUp(this, new KeyEventArgs { RoutedEvent = InputElement.KeyUpEvent, Key = Key.F5 });

        // Assert
        Assert.Equal([Key.F5], viewModel.KeysUp);
    }
}