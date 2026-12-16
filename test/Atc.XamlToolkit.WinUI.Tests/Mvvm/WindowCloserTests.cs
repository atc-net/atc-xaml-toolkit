namespace Atc.XamlToolkit.WinUI.Tests.Mvvm;

[Collection(nameof(XamlWindowGroup))]
public sealed class WindowCloserTests(XamlUiThread ui)
{
    [Theory]
    [InlineData(true)]
    [InlineData(null)]
    public async Task RequestClose_ClosesTheWindow(bool? dialogResult)
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var viewModel = new CloseRequestingViewModel();
        var closed = false;
        await host.ShowAsync(host.Run(() => new Grid()));
        host.Run(() =>
        {
            host.Window.Closed += (_, _) => closed = true;
            WindowCloser.Attach(host.Window, viewModel);
        });

        // Act
        host.Run(() => viewModel.Close(dialogResult));

        // Assert
        Assert.True(await host.WaitUntilAsync(() => closed));
    }

    [Fact]
    public async Task RequestClose_ClosesWhenTheQueueRuns()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var viewModel = new CloseRequestingViewModel();
        var closed = false;
        await host.ShowAsync(host.Run(() => new Grid()));
        host.Run(() =>
        {
            host.Window.Closed += (_, _) => closed = true;
            WindowCloser.Attach(host.Window, viewModel);
        });

        // Act
        var closedAtOnce = host.Run(() =>
        {
            viewModel.Close(dialogResult: null);
            return closed;
        });

        // Assert
        Assert.False(closedAtOnce);
        Assert.True(await host.WaitUntilAsync(() => closed));
    }

    [Fact]
    public async Task RequestFromABackgroundThread_ClosesTheWindow()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var viewModel = new CloseRequestingViewModel();
        var closed = false;
        await host.ShowAsync(host.Run(() => new Grid()));
        host.Run(() =>
        {
            host.Window.Closed += (_, _) => closed = true;
            WindowCloser.Attach(host.Window, viewModel);
        });

        // Act
        await Task.Run(() => viewModel.Close(dialogResult: null), TestContext.Current.CancellationToken);

        // Assert
        Assert.True(await host.WaitUntilAsync(() => closed));
    }

    [Fact]
    public async Task RequestBeforeTheWindowIsActivated_ClosesWhenItIs()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var viewModel = new CloseRequestingViewModel();
        var closed = false;
        host.Run(() =>
        {
            host.Window.Closed += (_, _) => closed = true;
            WindowCloser.Attach(host.Window, viewModel);
            viewModel.Close(dialogResult: null);
        });
        await host.WaitForQueuedWorkAsync();
        var closedBeforeActivated = host.Run(() => closed);

        // Act
        host.Run(() =>
        {
            host.Window.Content = new Grid();
            host.Window.Activate();
        });

        // Assert
        Assert.False(closedBeforeActivated);
        Assert.True(await host.WaitUntilAsync(() => closed));
    }

    [Fact]
    public async Task Dispose_StopsListening()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var viewModel = new CountingCloseSource();
        var closed = false;
        await host.ShowAsync(host.Run(() => new Grid()));
        var closer = host.Run(() =>
        {
            host.Window.Closed += (_, _) => closed = true;
            return WindowCloser.Attach(host.Window, viewModel);
        });

        // Act
        host.Run(closer.Dispose);
        host.Run(() => viewModel.Close(dialogResult: null));
        await host.WaitForQueuedWorkAsync();

        // Assert
        Assert.False(host.Run(() => closed));
        Assert.Equal(0, host.Run(() => viewModel.HandlerCount));
    }

    [Fact]
    public async Task DisposeAfterARequest_IgnoresTheQueuedRequest()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var viewModel = new CloseRequestingViewModel();
        var closed = false;
        await host.ShowAsync(host.Run(() => new Grid()));
        var closer = host.Run(() =>
        {
            host.Window.Closed += (_, _) => closed = true;
            return WindowCloser.Attach(host.Window, viewModel);
        });

        // Act
        host.Run(() =>
        {
            viewModel.Close(dialogResult: null);
            closer.Dispose();
        });
        await host.WaitForQueuedWorkAsync();

        // Assert
        Assert.False(host.Run(() => closed));
    }

    [Fact]
    public async Task ClosedWindow_StopsListening()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var viewModel = new CountingCloseSource();
        await host.ShowAsync(host.Run(() => new Grid()));
        host.Run(() => WindowCloser.Attach(host.Window, viewModel));

        // Act
        host.Run(host.Window.Close);

        // Assert
        Assert.Equal(0, host.Run(() => viewModel.HandlerCount));
    }

    [Fact]
    public async Task RequestAfterTheWindowClosed_IsIgnored()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var viewModel = new CloseRequestingViewModel();
        await host.ShowAsync(host.Run(() => new Grid()));
        host.Run(() => WindowCloser.Attach(host.Window, viewModel));
        host.Run(host.Window.Close);

        // Act
        var exception = Record.Exception(() => host.Run(() => viewModel.Close(dialogResult: null)));
        await host.WaitForQueuedWorkAsync();

        // Assert
        Assert.Null(exception);
    }

    /// <summary>
    /// A Closed handler that runs before the closer's and keeps the window open: the closer goes on listening.
    /// </summary>
    /// <returns>A <see cref="Task"/> that represents the asynchronous test.</returns>
    [Fact]
    public async Task ClosedHandlerThatKeepsTheWindowOpen_KeepsTheCloser()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var viewModel = new CloseRequestingViewModel();
        var closings = 0;
        var closed = false;
        await host.ShowAsync(host.Run(() => new Grid()));
        host.Run(() =>
        {
            host.Window.Closed += (_, e) =>
            {
                e.Handled = ++closings == 1;
                closed = !e.Handled;
            };
            WindowCloser.Attach(host.Window, viewModel);
            host.Window.Close();
        });
        var closedByTheFirstClose = host.Run(() => closed);

        // Act
        host.Run(() => viewModel.Close(dialogResult: null));

        // Assert
        Assert.False(closedByTheFirstClose);
        Assert.True(await host.WaitUntilAsync(() => closed));
    }

    [Fact]
    public void Attach_WithoutAWindowOrAViewModel_Throws()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => WindowCloser.Attach(null!, new CloseRequestingViewModel()));
        host.Run(() => Assert.Throws<ArgumentNullException>(() => WindowCloser.Attach(host.Window, null!)));
    }
}