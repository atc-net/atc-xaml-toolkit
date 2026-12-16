namespace Atc.XamlToolkit.Avalonia.Tests.Mvvm;

public sealed class WindowCloserTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ShowDialog_RequestCloseWithResult_ClosesAndReturnsTheResult(
        bool dialogResult)
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = new global::Avalonia.Controls.Window();
            WindowCloser.SetSource(window, viewModel);
            var result = ShowDialog<bool?>(window);

            // Act
            viewModel.Close(dialogResult);
            HeadlessRunner.PumpDispatcher();

            // Assert
            Assert.Equal(dialogResult, ResultOf(result));
        });

    [Fact]
    public void ShowDialog_RequestCloseWithoutResult_ReturnsNull()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = new global::Avalonia.Controls.Window();
            WindowCloser.SetSource(window, viewModel);
            var result = ShowDialog<bool?>(window);

            // Act
            viewModel.Close(dialogResult: null);
            HeadlessRunner.PumpDispatcher();

            // Assert
            Assert.Null(ResultOf(result));
        });

    [Fact]
    public void ShowDialogOfBool_RequestCloseWithoutResult_ReturnsFalse()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = new global::Avalonia.Controls.Window();
            WindowCloser.SetSource(window, viewModel);
            var result = ShowDialog<bool>(window);

            // Act
            viewModel.Close(dialogResult: null);
            HeadlessRunner.PumpDispatcher();

            // Assert
            Assert.False(ResultOf(result));
        });

    [Theory]
    [InlineData(true)]
    [InlineData(null)]
    public void Show_RequestClose_Closes(bool? dialogResult)
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = ShownWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, viewModel);

            // Act
            var exception = Record.Exception(() =>
            {
                viewModel.Close(dialogResult);
                HeadlessRunner.PumpDispatcher();
            });

            // Assert
            Assert.Null(exception);
            Assert.True(closed);
        });

    [Fact]
    public void RequestClose_ClosesWhenTheDispatcherRuns()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = ShownWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, viewModel);

            // Act
            viewModel.Close(dialogResult: null);
            var closedAtOnce = closed;
            HeadlessRunner.PumpDispatcher();

            // Assert
            Assert.False(closedAtOnce);
            Assert.True(closed);
        });

    [Fact]
    public void SourceSetAfterTheWindowIsShown_Closes()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = ShownWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, viewModel);

            // Act
            viewModel.Close(dialogResult: true);
            HeadlessRunner.PumpDispatcher();

            // Assert
            Assert.True(closed);
            Assert.Same(viewModel, WindowCloser.GetSource(window));
        });

    [Fact]
    public void ChangingSource_UnsubscribesFromTheOldViewModel()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var oldViewModel = new CountingCloseSource();
            var newViewModel = new CountingCloseSource();
            var window = ShownWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, oldViewModel);

            // Act
            WindowCloser.SetSource(window, newViewModel);
            oldViewModel.Close(dialogResult: null);
            HeadlessRunner.PumpDispatcher();

            // Assert
            Assert.False(closed);
            Assert.Equal(0, oldViewModel.HandlerCount);
            Assert.Equal(1, newViewModel.HandlerCount);
            window.Close();
        });

    [Fact]
    public void ChangingSource_IgnoresARequestAlreadyQueued()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var oldViewModel = new CloseRequestingViewModel();
            var window = ShownWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, oldViewModel);
            oldViewModel.Close(dialogResult: null);

            // Act
            WindowCloser.SetSource(window, new CloseRequestingViewModel());
            HeadlessRunner.PumpDispatcher();

            // Assert
            Assert.False(closed);
            window.Close();
        });

    [Fact]
    public void ClearingSource_UnsubscribesFromTheViewModel()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CountingCloseSource();
            var window = ShownWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, viewModel);

            // Act
            WindowCloser.SetSource(window, value: null);
            viewModel.Close(dialogResult: null);
            HeadlessRunner.PumpDispatcher();

            // Assert
            Assert.False(closed);
            Assert.Equal(0, viewModel.HandlerCount);
            window.Close();
        });

    [Fact]
    public void ClosedWindow_StopsListening()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CountingCloseSource();
            var window = ShownWindow();
            WindowCloser.SetSource(window, viewModel);

            // Act
            window.Close();

            // Assert
            Assert.Equal(0, viewModel.HandlerCount);
        });

    [Fact]
    public void RequestFromABackgroundThread_ClosesTheWindow()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = ShownWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, viewModel);

            // Act
            Task.Run(() => viewModel.Close(dialogResult: null)).GetAwaiter().GetResult();
            HeadlessRunner.PumpDispatcher();

            // Assert
            Assert.True(closed);
        });

    [Fact]
    public void RequestFromAClosingHandler_LetsTheCloseGoAheadWithoutRaisingClosingAgain()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = ShownWindow();
            var closings = 0;
            var closed = false;
            window.Closing += (_, _) =>
            {
                closings++;
                viewModel.Close(dialogResult: null);
            };
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, viewModel);

            // Act
            window.Close();
            var exception = Record.Exception(HeadlessRunner.PumpDispatcher);

            // Assert
            Assert.Null(exception);
            Assert.True(closed);
            Assert.Equal(1, closings);
        });

    [Fact]
    public void ShowDialog_RequestFromAClosingHandlerThatCancels_ClosesAfterwardsAndReturnsTheResult()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = new global::Avalonia.Controls.Window();
            var closings = 0;
            var depth = 0;
            var maxDepth = 0;
            window.Closing += (_, e) =>
            {
                depth++;
                maxDepth = global::System.Math.Max(maxDepth, depth);
                closings++;

                if (closings == 1)
                {
                    e.Cancel = true;
                    viewModel.Close(dialogResult: true);
                }

                depth--;
            };
            WindowCloser.SetSource(window, viewModel);
            var result = ShowDialog<bool?>(window);

            // Act
            window.Close();
            HeadlessRunner.PumpDispatcher();

            // Assert
            Assert.True(ResultOf(result));
            Assert.Equal(2, closings);
            Assert.Equal(1, maxDepth);
        });

    /// <summary>
    /// Avalonia keeps the result of a cancelled Close(result) on the window; the request's own result wins.
    /// </summary>
    [Fact]
    public void ShowDialog_RequestAfterACancelledCloseWithAResult_ReturnsTheRequestsResult()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = new global::Avalonia.Controls.Window();
            var closings = 0;
            window.Closing += (_, e) => e.Cancel = ++closings == 1;
            WindowCloser.SetSource(window, viewModel);
            var result = ShowDialog<bool?>(window);
            window.Close(dialogResult: true);
            HeadlessRunner.PumpDispatcher();

            // Act
            viewModel.Close(dialogResult: null);
            HeadlessRunner.PumpDispatcher();

            // Assert
            Assert.Null(ResultOf(result));
        });

    [Fact]
    public void RequestAfterTheWindowClosed_IsIgnored()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = ShownWindow();
            WindowCloser.SetSource(window, viewModel);
            window.Close();

            // Act
            var exception = Record.Exception(() =>
            {
                viewModel.Close(dialogResult: true);
                HeadlessRunner.PumpDispatcher();
            });

            // Assert
            Assert.Null(exception);
        });

    [Fact]
    public void Show_RequestBeforeTheWindowIsShown_ClosesWhenShown()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = new global::Avalonia.Controls.Window();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, viewModel);
            viewModel.Close(dialogResult: null);
            HeadlessRunner.PumpDispatcher();
            var closedBeforeShown = closed;

            // Act
            var exception = Record.Exception(() =>
            {
                window.Show();
                HeadlessRunner.PumpDispatcher();
            });

            // Assert
            Assert.Null(exception);
            Assert.False(closedBeforeShown);
            Assert.True(closed);
        });

    [Fact]
    public void ShowDialog_RequestsBeforeTheWindowIsShown_ClosesWhenShownWithTheLastResult()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = new global::Avalonia.Controls.Window();
            WindowCloser.SetSource(window, viewModel);
            viewModel.Close(dialogResult: false);
            viewModel.Close(dialogResult: true);
            HeadlessRunner.PumpDispatcher();

            // Act
            var result = ShowDialog<bool?>(window);
            HeadlessRunner.PumpDispatcher();

            // Assert
            Assert.True(ResultOf(result));
        });

    [Fact]
    public void Show_RequestOnAWindowThatWasShownAndHidden_Closes()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = new global::Avalonia.Controls.Window();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            WindowCloser.SetSource(window, viewModel);
            window.Show();
            HeadlessRunner.PumpDispatcher();
            window.Hide();
            HeadlessRunner.PumpDispatcher();

            // Act
            viewModel.Close(dialogResult: null);
            HeadlessRunner.PumpDispatcher();

            // Assert
            Assert.True(closed);
        });

    [Fact]
    public void SourceSetWhileTheWindowIsHidden_Closes()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var viewModel = new CloseRequestingViewModel();
            var window = ShownWindow();
            var closed = false;
            window.Closed += (_, _) => closed = true;
            window.Hide();
            HeadlessRunner.PumpDispatcher();
            WindowCloser.SetSource(window, viewModel);

            // Act
            viewModel.Close(dialogResult: null);
            HeadlessRunner.PumpDispatcher();

            // Assert
            Assert.True(closed);
        });

    [Fact]
    public void GetSourceAndSetSource_WithoutAWindow_Throw()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => WindowCloser.GetSource(null!));
        Assert.Throws<ArgumentNullException>(() => WindowCloser.SetSource(null!, new CloseRequestingViewModel()));
    }

    private static global::Avalonia.Controls.Window ShownWindow()
    {
        var window = new global::Avalonia.Controls.Window();
        window.Show();
        HeadlessRunner.PumpDispatcher();
        return window;
    }

    /// <summary>
    /// A dialog needs an owner that is shown. The owner is closed after the dialog: closed from the
    /// dialog's Closed handler, it would raise Closing on the dialog again.
    /// </summary>
    private static Task<TResult> ShowDialog<TResult>(
        global::Avalonia.Controls.Window dialog)
    {
        var owner = ShownWindow();
        dialog.Closed += (_, _) => Dispatcher.UIThread.Post(owner.Close);
        var result = dialog.ShowDialog<TResult>(owner);
        HeadlessRunner.PumpDispatcher();
        return result;
    }

    private static TResult ResultOf<TResult>(Task<TResult> dialog)
    {
        Assert.True(dialog.IsCompletedSuccessfully, "The dialog did not close.");
        return dialog.GetAwaiter().GetResult();
    }
}