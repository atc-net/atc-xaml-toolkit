namespace Atc.XamlToolkit.Wpf.Tests.Command;

/// <summary>
/// RaiseCanExecuteChanged reaches the handlers of its own command only, on the thread each was added on, and once for
/// raises that come before the dispatcher gets to run it. WPF's own requery after input still reaches the handlers.
/// </summary>
[SuppressMessage("Design", "CA1030:Use events where appropriate", Justification = "The test names name the method under test.")]
public sealed class CanExecuteChangedScopeTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task RaiseCanExecuteChanged_DoesNotRaiseTheEventOfAnotherCommand()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var first = new RelayCommand(() => { }, () => true);
        var second = new RelayCommand(() => { }, () => true);
        var firstCount = 0;
        var secondCount = 0;

        await ui.Dispatcher.InvokeAsync(() =>
        {
            first.CanExecuteChanged += (_, _) => firstCount++;
            second.CanExecuteChanged += (_, _) => secondCount++;
        });

        // Act
        await ui.Dispatcher.InvokeAsync(first.RaiseCanExecuteChanged);
        await Flush(ui);

        // Assert
        Assert.Equal(1, firstCount);
        Assert.Equal(0, secondCount);
    }

    [Fact]
    public async Task RaiseCanExecuteChanged_CalledSeveralTimesBeforeTheDispatcherRuns_RaisesTheEventOnce()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var command = new RelayCommand(() => { }, () => true);
        var count = 0;
        await ui.Dispatcher.InvokeAsync(() => command.CanExecuteChanged += (_, _) => count++);

        // Act
        await ui.Dispatcher.InvokeAsync(() =>
        {
            for (var i = 0; i < 10; i++)
            {
                command.RaiseCanExecuteChanged();
            }
        });

        await Flush(ui);

        // Assert
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task RaiseCanExecuteChanged_AfterTheEventWasRaised_RaisesItAgain()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var command = new RelayCommand(() => { }, () => true);
        var count = 0;
        await ui.Dispatcher.InvokeAsync(() => command.CanExecuteChanged += (_, _) => count++);

        // Act
        await ui.Dispatcher.InvokeAsync(command.RaiseCanExecuteChanged);
        await Flush(ui);
        await ui.Dispatcher.InvokeAsync(command.RaiseCanExecuteChanged);
        await Flush(ui);

        // Assert
        Assert.Equal(2, count);
    }

    [Fact]
    public async Task RaiseCanExecuteChanged_RaisesEachHandlerOnTheThreadItWasAddedOn()
    {
        // Arrange
        using var firstUi = new DispatcherThread();
        using var secondUi = new DispatcherThread();
        var command = new RelayCommand(() => { }, () => true);
        Thread? firstRaisedOn = null;
        Thread? secondRaisedOn = null;
        using var firstRaised = new ManualResetEventSlim();
        using var secondRaised = new ManualResetEventSlim();

        await firstUi.Dispatcher.InvokeAsync(() => command.CanExecuteChanged += (_, _) =>
        {
            firstRaisedOn = Thread.CurrentThread;
            firstRaised.Set();
        });

        await secondUi.Dispatcher.InvokeAsync(() => command.CanExecuteChanged += (_, _) =>
        {
            secondRaisedOn = Thread.CurrentThread;
            secondRaised.Set();
        });

        // Act
        await Task.Run(command.RaiseCanExecuteChanged, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(firstRaised.Wait(Timeout, TestContext.Current.CancellationToken), "The first handler was not raised.");
        Assert.True(secondRaised.Wait(Timeout, TestContext.Current.CancellationToken), "The second handler was not raised.");
        Assert.Same(firstUi.Thread, firstRaisedOn);
        Assert.Same(secondUi.Thread, secondRaisedOn);
    }

    [Fact]
    public async Task RaiseCanExecuteChanged_AfterAHandlerWasRemoved_DoesNotRaiseIt()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var command = new RelayCommand(() => { }, () => true);
        var removedCount = 0;
        var keptCount = 0;
        var removed = new EventHandler((_, _) => removedCount++);

        await ui.Dispatcher.InvokeAsync(() =>
        {
            command.CanExecuteChanged += removed;
            command.CanExecuteChanged += (_, _) => keptCount++;
            command.CanExecuteChanged -= removed;
        });

        // Act
        await ui.Dispatcher.InvokeAsync(command.RaiseCanExecuteChanged);
        await Flush(ui);

        // Assert
        Assert.Equal(0, removedCount);
        Assert.Equal(1, keptCount);
    }

    [Fact]
    public async Task RequerySuggested_StillRaisesTheEventOfACommand()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var command = new RelayCommand(() => { }, () => true);
        var count = 0;
        await ui.Dispatcher.InvokeAsync(() => command.CanExecuteChanged += (_, _) => count++);

        // Act: WPF raises RequerySuggested on its own after input.
        await ui.Dispatcher.InvokeAsync(CommandManager.InvalidateRequerySuggested);
        await Flush(ui);

        // Assert
        Assert.True(count >= 1, "The event was not raised by the requery.");
    }

    [Fact]
    public void RaiseCanExecuteChanged_ForAHandlerAddedOnAThreadWithoutADispatcher_RaisesItAtOnce()
    {
        // Arrange
        var command = new RelayCommand(() => { }, () => true);
        var count = 0;

        // A new thread, because a pool thread may have a dispatcher from an earlier use of CommandManager.
        var thread = new Thread(() =>
        {
            command.CanExecuteChanged += (_, _) => count++;
            command.RaiseCanExecuteChanged();
        });

        // Act
        thread.Start();
        thread.Join();

        // Assert
        Assert.Equal(1, count);
    }

    /// <summary>
    /// Runs what is queued at Background priority, which is where the event is raised.
    /// </summary>
    private static async Task Flush(DispatcherThread ui)
        => await ui.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
}