namespace Atc.XamlToolkit.Wpf.Tests.Mvvm;

public sealed class WindowCloserTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ShowDialog_RequestCloseWithResult_ClosesAndReturnsTheResult(
        bool dialogResult)
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            WindowCloser.SetSource(window, viewModel);
            window.Loaded += (_, _) => _ = window.Dispatcher.BeginInvoke(() => viewModel.Close(dialogResult));

            // Act
            var result = ShowDialogWithTimeout(window);

            // Assert
            Assert.Equal(dialogResult, result);
        });

    [Fact]
    public void ShowDialog_RequestCloseWithoutResult_Closes()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, viewModel);
            window.Loaded += (_, _) => _ = window.Dispatcher.BeginInvoke(() => viewModel.Close(dialogResult: null));

            // Act
            ShowDialogWithTimeout(window);

            // Assert
            Assert.True(closed);
        });

    [Theory]
    [InlineData(true)]
    [InlineData(null)]
    public void Show_RequestClose_ClosesWithoutThrowing(bool? dialogResult)
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, viewModel);
            window.Show();
            StaThreadRunner.PumpDispatcher();

            // Act
            var exception = Record.Exception(() => viewModel.Close(dialogResult));

            // Assert
            Assert.Null(exception);
            Assert.True(closed);
        });

    [Fact]
    public void ChangingSource_UnsubscribesFromTheOldViewModel()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var oldViewModel = new CloseRequestingViewModel();
            var newViewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, oldViewModel);
            window.Show();
            StaThreadRunner.PumpDispatcher();

            // Act
            WindowCloser.SetSource(window, newViewModel);
            oldViewModel.Close(dialogResult: null);
            var closedByOldViewModel = closed;
            newViewModel.Close(dialogResult: null);

            // Assert
            Assert.False(closedByOldViewModel);
            Assert.True(closed);
        });

    [Fact]
    public void ChangingSource_IgnoresARequestAlreadyQueuedFromABackgroundThread()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var oldViewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, oldViewModel);
            window.Show();
            StaThreadRunner.PumpDispatcher();
            Task.Run(() => oldViewModel.Close(dialogResult: null)).Wait(TestContext.Current.CancellationToken);

            // Act
            WindowCloser.SetSource(window, new CloseRequestingViewModel());
            StaThreadRunner.PumpDispatcher();

            // Assert
            Assert.False(closed);
            window.Close();
        });

    [Fact]
    public void ClearingSource_UnsubscribesFromTheViewModel()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, viewModel);
            window.Show();
            StaThreadRunner.PumpDispatcher();

            // Act
            WindowCloser.SetSource(window, value: null);
            viewModel.Close(dialogResult: null);

            // Assert
            Assert.False(closed);
            window.Close();
        });

    [Fact]
    public void RequestFromABackgroundThread_ClosesTheWindow()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, viewModel);
            window.Show();
            StaThreadRunner.PumpDispatcher();

            // Act
            Task.Run(() => viewModel.Close(dialogResult: true)).Wait(TestContext.Current.CancellationToken);
            StaThreadRunner.PumpDispatcher();

            // Assert
            Assert.True(closed);
        });

    [Fact]
    public void RequestWhileTheWindowIsClosing_IsIgnored()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            WindowCloser.SetSource(window, viewModel);
            window.Closing += (_, _) => viewModel.Close(dialogResult: true);
            window.Show();
            StaThreadRunner.PumpDispatcher();

            // Act
            var exception = Record.Exception(window.Close);

            // Assert
            Assert.Null(exception);
        });

    [Fact]
    public void RequestAfterTheWindowClosed_IsIgnored()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            WindowCloser.SetSource(window, viewModel);
            window.Show();
            StaThreadRunner.PumpDispatcher();
            window.Close();

            // Act
            var exception = Record.Exception(() => viewModel.Close(dialogResult: true));

            // Assert
            Assert.Null(exception);
        });

    [Fact]
    public void ShowDialog_RequestRightAfterACancelledClose_ClosesAndReturnsTheResult()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            WindowCloser.SetSource(window, viewModel);
            CancelTheFirstClose(window);
            window.Loaded += (_, _) => _ = window.Dispatcher.BeginInvoke(
                DispatcherPriority.Send,
                () =>
                {
                    window.Close();
                    viewModel.Close(dialogResult: true);
                });

            // Act
            var result = ShowDialogWithTimeout(window);

            // Assert
            Assert.True(result);
        });

    [Fact]
    public void Show_RequestRightAfterACancelledClose_Closes()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, viewModel);
            CancelTheFirstClose(window);
            window.Show();
            StaThreadRunner.PumpDispatcher();
            window.Close();

            // Act
            viewModel.Close(dialogResult: null);
            StaThreadRunner.PumpDispatcher();

            // Assert
            Assert.True(closed);
        });

    [Fact]
    public void ShowDialog_RequestDuringAClosingThatIsCancelled_ClosesAfterwardsAndReturnsTheResult()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            WindowCloser.SetSource(window, viewModel);
            var isFirstClose = true;
            window.Closing += (_, e) =>
            {
                if (!isFirstClose)
                {
                    return;
                }

                isFirstClose = false;
                viewModel.Close(dialogResult: true);
                e.Cancel = true;
            };
            window.Loaded += (_, _) => _ = window.Dispatcher.BeginInvoke(window.Close);

            // Act
            var result = ShowDialogWithTimeout(window);

            // Assert
            Assert.True(result);
        });

    [Fact]
    public void RequestDuringAClosingHandlerThatRunsTheDispatcher_DoesNotThrow()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            WindowCloser.SetSource(window, viewModel);
            var isFirstClose = true;
            window.Closing += (_, e) =>
            {
                if (!isFirstClose)
                {
                    return;
                }

                isFirstClose = false;
                viewModel.Close(dialogResult: null);

                // As a message box shown from a Closing handler does.
                StaThreadRunner.PumpDispatcher();
                e.Cancel = true;
            };
            window.Show();
            StaThreadRunner.PumpDispatcher();

            // Act
            var exception = Record.Exception(window.Close);

            // Assert
            Assert.Null(exception);
            window.Close();
        });

    [Fact]
    public void RequestWhenAClosingHandlerThrows_ThrowsTheException()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            WindowCloser.SetSource(window, viewModel);
            window.Closing += (_, _) => throw new InvalidOperationException("Thrown by the app.");
            window.Show();
            StaThreadRunner.PumpDispatcher();

            // Act
            var exception = Record.Exception(() => viewModel.Close(dialogResult: null));

            // Assert
            Assert.Equal("Thrown by the app.", exception?.Message);
        });

    private static void CancelTheFirstClose(Window window)
    {
        var isFirstClose = true;
        window.Closing += (_, e) =>
        {
            e.Cancel = isFirstClose;
            isFirstClose = false;
        };
    }

    // Fails the test instead of hanging it when the window is not closed on request.
    private static bool? ShowDialogWithTimeout(Window window)
    {
        var timedOut = false;
        var timer = new DispatcherTimer(
            TimeSpan.FromSeconds(10),
            DispatcherPriority.Normal,
            (sender, _) =>
            {
                ((DispatcherTimer)sender!).Stop();
                timedOut = true;
                window.Close();
            },
            window.Dispatcher);

        var result = window.ShowDialog();
        timer.Stop();

        Assert.False(timedOut, "The window was not closed on request.");
        return result;
    }

    private static Window CreateWindow()
        => new()
        {
            Width = 200,
            Height = 100,
            ShowActivated = false,
            ShowInTaskbar = false,
            WindowStyle = WindowStyle.None,
        };
}