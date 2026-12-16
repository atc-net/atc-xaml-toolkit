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
    public void RequestWhileTheWindowIsClosing_LetsTheCloseGoAhead()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, viewModel);
            window.Closing += (_, _) => viewModel.Close(dialogResult: true);
            window.Show();
            StaThreadRunner.PumpDispatcher();

            // Act
            var exception = Record.Exception(window.Close);

            // Assert
            Assert.Null(exception);
            Assert.True(closed);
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
    public void Show_RequestDuringAClosingHandlerThatRunsTheDispatcher_ClosesAfterTheCancelledClose()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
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
                PumpFor(MessageBoxTime);
                e.Cancel = true;
            };
            window.Show();
            StaThreadRunner.PumpDispatcher();

            // Act
            var exception = Record.Exception(window.Close);

            // Assert
            Assert.Null(exception);
            Assert.True(PumpUntil(() => closed));
        });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ShowDialog_RequestDuringAClosingHandlerThatRunsTheDispatcher_ReturnsTheResult(
        bool isCloseCancelled)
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
                PumpFor(MessageBoxTime);
                e.Cancel = isCloseCancelled;
            };
            window.Loaded += (_, _) => _ = window.Dispatcher.BeginInvoke(window.Close);

            // Act
            var result = ShowDialogWithTimeout(window);

            // Assert
            Assert.True(result);
        });

    /// <summary>
    /// A Closing handler that cancels every close and requests one makes the window try to close
    /// again and again; input runs in between, and the tries come about every 100 milliseconds.
    /// </summary>
    [Fact]
    public void Show_ClosingHandlerThatCancelsEveryCloseAndRequestsOne_LetsInputRunInBetween()
        => StaThreadRunner.Run(() =>
        {
            // Arrange - the handler gives up after 200 tries, so a dispatcher it blocks gets free again
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, viewModel);
            var isMisbehaving = true;
            var closeAttempts = 0;
            window.Closing += (_, e) =>
            {
                if (!isMisbehaving || closeAttempts == 200)
                {
                    return;
                }

                closeAttempts++;
                viewModel.Close(dialogResult: null);
                e.Cancel = true;
            };
            window.Show();
            StaThreadRunner.PumpDispatcher();
            int? attemptsWhenInputRan = null;

            // Act
            window.Close();
            _ = window.Dispatcher.BeginInvoke(DispatcherPriority.Input, () => attemptsWhenInputRan = closeAttempts);
            PumpUntil(() => attemptsWhenInputRan is not null);
            PumpFor(TimeSpan.FromMilliseconds(300));
            var attemptsAfterInput = closeAttempts - attemptsWhenInputRan;
            isMisbehaving = false;

            // Assert
            Assert.Equal(1, attemptsWhenInputRan);
            Assert.InRange(attemptsAfterInput!.Value, 0, 10);
            Assert.True(PumpUntil(() => closed));
        });

    [Fact]
    public void RequestWhenAClosingHandlerThrows_LeavesTheExceptionToTheAppAndDoesNotCloseAgain()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            WindowCloser.SetSource(window, viewModel);
            var closingCalls = 0;
            window.Closing += (_, _) =>
            {
                closingCalls++;
                throw new InvalidOperationException("Thrown by the app.");
            };
            var exceptions = HandleDispatcherExceptions(window.Dispatcher);
            window.Show();
            StaThreadRunner.PumpDispatcher();

            // Act
            viewModel.Close(dialogResult: null);
            PumpFor(MessageBoxTime);

            // Assert
            Assert.Equal("Thrown by the app.", Assert.Single(exceptions).Message);
            Assert.Equal(1, closingCalls);
        });

    [Fact]
    public void Show_RequestFromAClosingHandlerBeforeTheCloser_ClosesAfterTheCancelledClose()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            var isFirstClose = true;
            window.Closing += (_, e) =>
            {
                if (!isFirstClose)
                {
                    return;
                }

                isFirstClose = false;
                viewModel.Close(dialogResult: null);
                e.Cancel = true;
            };

            // The usual order: a Closing handler from XAML is added before the Source binding resolves.
            WindowCloser.SetSource(window, viewModel);
            window.Show();
            StaThreadRunner.PumpDispatcher();

            // Act
            var exception = Record.Exception(window.Close);

            // Assert
            Assert.Null(exception);
            Assert.True(PumpUntil(() => closed));
        });

    [Fact]
    public void ShowDialog_RequestFromAClosingHandlerBeforeTheCloser_ClosesAfterTheCancelledCloseAndReturnsTheResult()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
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
            WindowCloser.SetSource(window, viewModel);
            window.Loaded += (_, _) => _ = window.Dispatcher.BeginInvoke(window.Close);

            // Act
            var result = ShowDialogWithTimeout(window);

            // Assert
            Assert.True(result);
        });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ShowDialog_RequestFromAClosingHandlerWhenTheCloseGoesAhead_ReturnsTheResult(
        bool isHandlerBeforeTheCloser)
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            CancelEventHandler requestClose = (_, _) => viewModel.Close(dialogResult: true);

            if (isHandlerBeforeTheCloser)
            {
                window.Closing += requestClose;
            }

            WindowCloser.SetSource(window, viewModel);

            if (!isHandlerBeforeTheCloser)
            {
                window.Closing += requestClose;
            }

            window.Loaded += (_, _) => _ = window.Dispatcher.BeginInvoke(window.Close);

            // Act
            var result = ShowDialogWithTimeout(window);

            // Assert
            Assert.True(result);
        });

    [Fact]
    public void Show_RequestOnAMaximizedWindowShownWithoutActivation_Closes()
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
            window.WindowState = WindowState.Maximized;
            StaThreadRunner.PumpDispatcher();

            // Act
            viewModel.Close(dialogResult: null);
            StaThreadRunner.PumpDispatcher();

            // Assert
            Assert.False(window.ShowActivated);
            Assert.True(closed);
        });

    [Fact]
    public void ShowDialog_RequestWhenAClosingHandlerThrows_LeavesTheExceptionToTheAppAndDoesNotCloseAgain()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            WindowCloser.SetSource(window, viewModel);
            var closingCalls = 0;
            window.Closing += (_, _) =>
            {
                closingCalls++;
                throw new InvalidOperationException("Thrown by the app.");
            };
            var exceptions = HandleDispatcherExceptions(window.Dispatcher);
            window.Loaded += (_, _) => _ = window.Dispatcher.BeginInvoke(
                () => viewModel.Close(dialogResult: true));

            // Act
            _ = ShowDialogWithTimeout(window);
            PumpFor(MessageBoxTime);

            // Assert
            Assert.Equal("Thrown by the app.", Assert.Single(exceptions).Message);
            Assert.Equal(1, closingCalls);
        });

    [Fact]
    public void ShowDialog_RequestBeforeTheWindowIsShown_ClosesWhenShownAndReturnsTheResult()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            WindowCloser.SetSource(window, viewModel);
            viewModel.Close(dialogResult: true);

            // Act
            var result = ShowDialogWithTimeout(window);

            // Assert
            Assert.True(result);
        });

    [Fact]
    public void Show_RequestBeforeTheWindowIsShown_ClosesWhenShown()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, viewModel);
            viewModel.Close(dialogResult: null);

            // Act
            window.Show();
            StaThreadRunner.PumpDispatcher();

            // Assert
            Assert.True(closed);
        });

    /// <summary>
    /// A window whose handle was created before it is shown, as WindowInteropHelper.EnsureHandle does
    /// for an owner or a hook, is still not shown.
    /// </summary>
    [Fact]
    public void ShowDialog_RequestBeforeTheWindowIsShownAfterEnsureHandle_ClosesWhenShownAndReturnsTheResult()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            WindowCloser.SetSource(window, viewModel);
            _ = new System.Windows.Interop.WindowInteropHelper(window).EnsureHandle();
            viewModel.Close(dialogResult: true);

            // Act
            var result = ShowDialogWithTimeout(window);

            // Assert
            Assert.True(result);
        });

    [Fact]
    public void Show_RequestBeforeTheWindowIsShownAfterEnsureHandle_ClosesWhenShown()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = CreateWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, viewModel);
            _ = new System.Windows.Interop.WindowInteropHelper(window).EnsureHandle();
            viewModel.Close(dialogResult: null);

            // Act
            var exception = Record.Exception(window.Show);
            StaThreadRunner.PumpDispatcher();

            // Assert
            Assert.Null(exception);
            Assert.True(closed);
        });

    [Fact]
    public void Show_RequestOnAWindowThatWasShownAndHidden_Closes()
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
            window.Hide();
            StaThreadRunner.PumpDispatcher();

            // Act
            viewModel.Close(dialogResult: null);
            StaThreadRunner.PumpDispatcher();

            // Assert
            Assert.True(closed);
        });

    /// <summary>
    /// About as long as a message box shown from a Closing handler stays open in a test: longer than
    /// the closer waits between tries.
    /// </summary>
    private static readonly TimeSpan MessageBoxTime = TimeSpan.FromMilliseconds(300);

    /// <summary>
    /// Runs the dispatcher until the condition holds, for at most ten seconds, and tells whether it
    /// holds. Timers run meanwhile.
    /// </summary>
    private static bool PumpUntil(Func<bool> condition)
    {
        var frame = new DispatcherFrame();
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var timer = new DispatcherTimer(
            TimeSpan.FromMilliseconds(10),
            DispatcherPriority.Background,
            (_, _) =>
            {
                if (condition() || stopwatch.Elapsed > TimeSpan.FromSeconds(10))
                {
                    frame.Continue = false;
                }
            },
            Dispatcher.CurrentDispatcher);

        Dispatcher.PushFrame(frame);
        timer.Stop();
        return condition();
    }

    /// <summary>
    /// Runs the dispatcher for the given time in a nested message loop, as a message box does.
    /// </summary>
    private static void PumpFor(TimeSpan duration)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(
            duration,
            DispatcherPriority.Normal,
            (_, _) => frame.Continue = false,
            Dispatcher.CurrentDispatcher);

        Dispatcher.PushFrame(frame);
        timer.Stop();
    }

    /// <summary>
    /// An exception from a Closing handler leaves the window procedure that WPF runs the handler in.
    /// Whether it then reaches the caller of Close depends on the machine: with a pen or touch device
    /// WPF hooks the thread's window messages, Windows sends WM_CLOSE through the kernel, and an
    /// exception that leaves the window procedure ends the process (0xC000041D). The dispatcher
    /// raises UnhandledException first on every machine, so the tests take the exception there, as
    /// an app does with Application.DispatcherUnhandledException.
    /// </summary>
    private static List<Exception> HandleDispatcherExceptions(
        Dispatcher dispatcher)
    {
        var exceptions = new List<Exception>();
        dispatcher.UnhandledException += (_, e) =>
        {
            exceptions.Add(e.Exception);
            e.Handled = true;
        };

        return exceptions;
    }

    private static void CancelTheFirstClose(Window window)
    {
        var isFirstClose = true;
        window.Closing += (_, e) =>
        {
            e.Cancel = isFirstClose;
            isFirstClose = false;
        };
    }

    /// <summary>
    /// Fails the test instead of hanging it when the window is not closed on request.
    /// </summary>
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