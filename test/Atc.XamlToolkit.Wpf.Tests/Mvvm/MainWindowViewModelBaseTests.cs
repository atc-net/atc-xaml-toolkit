namespace Atc.XamlToolkit.Wpf.Tests.Mvvm;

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

    [Fact]
    public void OnLoaded_Overridden_IsCalled()
    {
        // Arrange - called through the interface, as the code-behind of a window does
        var viewModel = new LifecycleMainWindowViewModel();
        IMainWindowViewModelBase sut = viewModel;

        // Act
        sut.OnLoaded(this, new RoutedEventArgs());

        // Assert
        Assert.Equal([nameof(IMainWindowViewModelBase.OnLoaded)], viewModel.Calls);
    }

    /// <summary>
    /// A window that sizes to its content declares no Width or Height; what counts is the size it got.
    /// </summary>
    [Fact]
    public void OnLoaded_ElementWithoutADeclaredSizeThatFillsTheWorkArea_Maximizes()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var sut = new TestMainWindowViewModelBase();
            var element = Arranged(new System.Windows.Controls.Border(), SystemParameters.WorkArea.Size);

            // Act
            sut.OnLoaded(element, new RoutedEventArgs());

            // Assert
            Assert.True(double.IsNaN(element.Width));
            Assert.Equal(WindowState.Maximized, sut.WindowState);
        });

    [Fact]
    public void OnLoaded_ElementSmallerThanTheWorkArea_StaysNormal()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var sut = new TestMainWindowViewModelBase();
            var workArea = SystemParameters.WorkArea;
            var element = Arranged(
                new System.Windows.Controls.Border(),
                new Size(workArea.Width / 2, workArea.Height / 2));

            // Act
            sut.OnLoaded(element, new RoutedEventArgs());

            // Assert
            Assert.Equal(WindowState.Normal, sut.WindowState);
        });

    [Fact]
    public void OnClosing_Overridden_IsCalled()
    {
        // Arrange - with no Application in this process, the base has nothing to shut down
        Assert.Null(Application.Current);
        var viewModel = new LifecycleMainWindowViewModel();
        IMainWindowViewModelBase sut = viewModel;

        // Act
        sut.OnClosing(this, new CancelEventArgs());

        // Assert
        Assert.Equal([nameof(IMainWindowViewModelBase.OnClosing)], viewModel.Calls);
    }

    [Fact]
    public void OnClosing_WithoutAnApplication_DoesNothing()
    {
        // Arrange
        Assert.Null(Application.Current);
        var sut = new TestMainWindowViewModelBase();

        // Act
        var exception = Record.Exception(() => sut.OnClosing(this, new CancelEventArgs()));

        // Assert
        Assert.Null(exception);
    }

    [Fact]
    public void OnKeyDown_Overridden_HandlesTheShortcutOfTheDerivedViewModel()
        => StaThreadRunner.Run(() =>
        {
            // Arrange - called through the interface, as the code-behind of a window does
            var viewModel = new ShortcutMainWindowViewModel();
            IMainWindowViewModelBase sut = viewModel;
            var window = StaThreadRunner.ShowInWindow(new System.Windows.Controls.Border());

            try
            {
                var e = CreateKeyEventArgs(window, Key.F5, Keyboard.KeyDownEvent);

                // Act
                sut.OnKeyDown(window, e);

                // Assert
                Assert.Equal(1, viewModel.RefreshCount);
                Assert.True(e.Handled);
                Assert.Equal(WindowState.Normal, viewModel.WindowState);
            }
            finally
            {
                window.Close();
            }
        });

    [Fact]
    public void OnKeyDown_Overridden_StillTogglesF11ThroughTheBase()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new ShortcutMainWindowViewModel();
            IMainWindowViewModelBase sut = viewModel;
            var window = StaThreadRunner.ShowInWindow(new System.Windows.Controls.Border());

            try
            {
                var e = CreateKeyEventArgs(window, Key.F11, Keyboard.KeyDownEvent);

                // Act
                sut.OnKeyDown(window, e);

                // Assert
                Assert.Equal(WindowState.Maximized, viewModel.WindowState);
                Assert.True(e.Handled);
                Assert.Equal(0, viewModel.RefreshCount);
            }
            finally
            {
                window.Close();
            }
        });

    [Fact]
    public void OnKeyUp_Overridden_IsCalled()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new ShortcutMainWindowViewModel();
            IMainWindowViewModelBase sut = viewModel;
            var window = StaThreadRunner.ShowInWindow(new System.Windows.Controls.Border());

            try
            {
                // Act
                sut.OnKeyUp(window, CreateKeyEventArgs(window, Key.F5, Keyboard.KeyUpEvent));

                // Assert
                Assert.Equal([Key.F5], viewModel.KeysUp);
            }
            finally
            {
                window.Close();
            }
        });

    private static FrameworkElement Arranged(
        FrameworkElement element,
        Size size)
    {
        element.Measure(size);
        element.Arrange(new Rect(size));
        return element;
    }

    private static KeyEventArgs CreateKeyEventArgs(
        Window window,
        Key key,
        RoutedEvent routedEvent)
        => new(Keyboard.PrimaryDevice, PresentationSource.FromVisual(window)!, timestamp: 0, key)
        {
            RoutedEvent = routedEvent,
        };
}