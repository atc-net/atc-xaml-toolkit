namespace Atc.XamlToolkit.Avalonia.Tests.Threading;

public sealed class AvaloniaUiDispatcherTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Fact]
    public void Constructor_NullDispatcher_ThrowsArgumentNullException()
        => Assert.Throws<ArgumentNullException>(() => new AvaloniaUiDispatcher(dispatcher: null!));

    [Fact]
    public void CheckAccess_FromAnotherThread_ReturnsFalse()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);

        // Act & Assert
        Assert.False(sut.CheckAccess());
    }

    [Fact]
    public void CheckAccess_OnTheUiThread_ReturnsTrue()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);

        // Act
        var actual = ui.Dispatcher.Invoke(sut.CheckAccess);

        // Assert
        Assert.True(actual);
    }

    [Fact]
    public void Invoke_FromAnotherThread_RunsOnTheUiThreadAndWaits()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);
        Thread? ranOn = null;

        // Act
        sut.Invoke(() => { ranOn = Thread.CurrentThread; });

        // Assert
        Assert.Same(ui.Thread, ranOn);
    }

    [Fact]
    public void Invoke_Func_FromAnotherThread_ReturnsTheResult()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);

        // Act
        var actual = sut.Invoke(() => Thread.CurrentThread);

        // Assert
        Assert.Same(ui.Thread, actual);
    }

    [Fact]
    public void Invoke_FromAnotherThread_ActionThrows_ThrowsToTheCaller()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => sut.Invoke(ThrowInvalidOperation));
    }

    [Fact]
    public async Task InvokeAsync_FromAnotherThread_RunsOnTheUiThread()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);
        Thread? ranOn = null;

        // Act
        await sut
            .InvokeAsync(() => { ranOn = Thread.CurrentThread; }, cancellationToken: TestContext.Current.CancellationToken)
            .WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.Same(ui.Thread, ranOn);
    }

    [Fact]
    public async Task InvokeAsync_FromAnotherThread_ActionThrows_FaultsTheTask()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);

        // Act
        var task = sut.InvokeAsync(ThrowInvalidOperation, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => task.WaitAsync(Timeout, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Invoke_OnTheUiThread_RunsBeforeReturningAndBeforeWorkQueuedEarlier()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);

        // Act - a nested message loop would run the queued work first
        var steps = ui.Dispatcher.Invoke(() =>
        {
            var list = new List<string>();
            ui.Dispatcher.Post(() => list.Add("queued"));
            sut.Invoke(() => list.Add("invoked"), UiDispatcherPriority.Low);
            list.Add("returned");
            return list.ToList();
        });

        // Assert
        Assert.Equal(["invoked", "returned"], steps);
    }

    [Fact]
    public void InvokeAsync_OnTheUiThread_RunsBeforeReturning()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);

        // Act
        var ranBeforeReturning = ui.Dispatcher.Invoke(() =>
        {
            var ran = false;
            _ = sut.InvokeAsync(() => { ran = true; }, cancellationToken: TestContext.Current.CancellationToken);
            return ran;
        });

        // Assert
        Assert.True(ranBeforeReturning);
    }

    [Fact]
    public async Task InvokeAsync_FuncOfTask_FromAnotherThread_CompletesWhenTheReturnedTaskCompletes()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);
        var work = new TaskCompletionSource();
        Thread? ranOn = null;

        // Act
        var task = sut.InvokeAsync(
            () =>
            {
                ranOn = Thread.CurrentThread;
                return work.Task;
            },
            cancellationToken: TestContext.Current.CancellationToken);

        await Task.Delay(100, TestContext.Current.CancellationToken);
        var completedBefore = task.IsCompleted;
        work.SetResult();
        await task.WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(completedBefore);
        Assert.Same(ui.Thread, ranOn);
    }

    [Fact]
    public async Task InvokeAsync_FuncOfTaskOfT_FromAnotherThread_ReturnsTheResultOfTheTask()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);

        // Act
        int actual = await sut
            .InvokeAsync(() => Task.FromResult(42), cancellationToken: TestContext.Current.CancellationToken)
            .WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(42, actual);
    }

    [Fact]
    public async Task InvokeAsync_CancelledWhileQueued_DoesNotRunTheWorkAndCancelsTheTask()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);
        using var cts = new CancellationTokenSource();
        var ran = false;
        using var gate = ui.Block();

        // Act
        var task = sut.InvokeAsync(() => { ran = true; }, cancellationToken: cts.Token);
        await cts.CancelAsync();
        gate.Set();

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task.WaitAsync(Timeout, TestContext.Current.CancellationToken));
        Assert.True(task.IsCanceled);
        Assert.False(ran);
    }

    [Fact]
    public async Task InvokeAsync_QueuedWhenTheDispatcherShutsDown_StillRunsOnce()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);
        var runs = 0;
        using var gate = ui.Block();

        // Act
        var task = sut.InvokeAsync(() => { Interlocked.Increment(ref runs); }, cancellationToken: TestContext.Current.CancellationToken);
        ui.Dispatcher.BeginInvokeShutdown(DispatcherPriority.Send);
        gate.Set();
        await task.WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal(1, runs);
    }

    [Fact]
    public async Task Invoke_QueuedWhenTheDispatcherShutsDown_StillRunsOnce()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);
        var runs = 0;
        using var gate = ui.Block();

        // Act
        var caller = Task.Run(() => sut.Invoke(() => { Interlocked.Increment(ref runs); }), TestContext.Current.CancellationToken);
        Assert.True(SpinWait.SpinUntil(() => ui.Dispatcher.HasJobsWithPriority(DispatcherPriority.Normal), Timeout));
        ui.Dispatcher.BeginInvokeShutdown(DispatcherPriority.Send);
        gate.Set();
        await caller.WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(1, runs);
    }

    /// <summary>
    /// The headless test session makes Application.Current visible only to code it runs, so the
    /// test's own thread sees no Application.
    /// </summary>
    [Fact]
    public void WithoutAnApplication_RunsOnTheCallingThread()
    {
        // Arrange
        Assert.Null(global::Avalonia.Application.Current);
        var sut = new AvaloniaUiDispatcher();
        Thread? ranOn = null;

        // Act (not Invoke: queued on the idle headless UI thread instead, it would wait forever)
        var task = sut.InvokeAsync(() => { ranOn = Thread.CurrentThread; }, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.True(sut.CheckAccess());
        Assert.True(task.IsCompletedSuccessfully);
        Assert.Same(Thread.CurrentThread, ranOn);
    }

    [Fact]
    public void WithoutADispatcherArgument_UsesTheApplicationsUiThread()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            Assert.NotNull(global::Avalonia.Application.Current);
            var sut = new AvaloniaUiDispatcher();
            var ran = false;

            // Act
            sut.Post(() => { ran = true; });
            var ranBeforeTheQueueRan = ran;
            HeadlessRunner.PumpDispatcher();

            // Assert
            Assert.True(sut.CheckAccess());
            Assert.False(ranBeforeTheQueueRan);
            Assert.True(ran);
        });

    [Fact]
    public void AfterTheDispatcherShutDown_RunsOnTheCallingThread()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);
        ui.Dispatcher.InvokeShutdown();
        Thread? ranOn = null;

        // Act
        var task = sut.InvokeAsync(() => { ranOn = Thread.CurrentThread; }, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.True(sut.CheckAccess());
        Assert.True(task.IsCompletedSuccessfully);
        Assert.Same(Thread.CurrentThread, ranOn);
    }

    [Fact]
    public void FirstUsedAfterTheDispatcherShutDown_RunsOnTheCallingThread()
    {
        // Arrange - the dispatcher shut down before any AvaloniaUiDispatcher used it
        using var ui = new DispatcherThread();
        ui.ShutDown();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);
        Thread? ranOn = null;

        // Act
        sut.Post(() => { ranOn = Thread.CurrentThread; });

        // Assert
        Assert.True(sut.CheckAccess());
        Assert.Same(Thread.CurrentThread, ranOn);
    }

    [Fact]
    public void FirstUsedWhileTheDispatcherShutsDown_RunsOnTheCallingThreadOnceItShutDown()
    {
        // Arrange - first used by a ShutdownStarted handler, after the handlers to call were taken
        using var ui = new DispatcherThread();
        AvaloniaUiDispatcher? sut = null;
        ui.Dispatcher.ShutdownStarted += (_, _) => sut = new AvaloniaUiDispatcher(ui.Dispatcher);
        ui.ShutDown();
        Thread? ranOn = null;

        // Act
        sut!.Post(() => { ranOn = Thread.CurrentThread; });

        // Assert
        Assert.True(sut.CheckAccess());
        Assert.Same(Thread.CurrentThread, ranOn);
    }

    [Fact]
    public async Task Post_OnTheUiThread_QueuesTheWork()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);
        var ran = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        // Act
        var ranBeforeReturning = await ui.Dispatcher.InvokeAsync(() =>
        {
            sut.Post(() => { ran.SetResult(); });
            return ran.Task.IsCompleted;
        });

        await ran.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(ranBeforeReturning);
    }

    [Fact]
    public async Task Post_ActionThrows_WithErrorHandler_ReportsTheException()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var errorHandler = new RecordingErrorHandler();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher, errorHandler);

        // Act
        sut.Post(ThrowInvalidOperation);
        var reported = await errorHandler.FirstError.WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.IsType<InvalidOperationException>(reported);
    }

    [Fact]
    public async Task Post_AsyncWorkThatFailsAfterAnAwait_WithErrorHandler_ReportsTheException()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var errorHandler = new RecordingErrorHandler();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher, errorHandler);

        // Act
        sut.Post(async () =>
        {
            await Task.Yield();
            throw new InvalidOperationException();
        });

        var reported = await errorHandler.FirstError.WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.IsType<InvalidOperationException>(reported);
    }

    [Fact]
    public async Task Post_ActionThrows_WithoutErrorHandler_GoesToTheDispatchersUnhandledExceptionHandling()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);
        var unhandled = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        ui.Dispatcher.UnhandledException += (_, e) =>
        {
            unhandled.TrySetResult(e.Exception);
            e.Handled = true;
        };

        // Act
        sut.Post(ThrowInvalidOperation);
        var actual = await unhandled.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.IsType<InvalidOperationException>(actual);
    }

    [Fact]
    public async Task Post_AsyncWorkThatFailsAfterAnAwait_WithoutErrorHandler_GoesToTheDispatchersUnhandledExceptionHandling()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);
        var unhandled = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        ui.Dispatcher.UnhandledException += (_, e) =>
        {
            unhandled.TrySetResult(e.Exception);
            e.Handled = true;
        };

        // Act
        sut.Post(async () =>
        {
            await Task.Yield();
            throw new InvalidOperationException();
        });

        var actual = await unhandled.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.IsType<InvalidOperationException>(actual);
    }

    [Fact]
    public async Task Priority_QueuedWorkRunsHighThenNormalThenLow()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new AvaloniaUiDispatcher(ui.Dispatcher);
        var order = new List<UiDispatcherPriority>();
        using var gate = ui.Block();

        // Act
        var tasks = new[]
        {
            sut.InvokeAsync(() => { order.Add(UiDispatcherPriority.Low); }, UiDispatcherPriority.Low, TestContext.Current.CancellationToken),
            sut.InvokeAsync(() => { order.Add(UiDispatcherPriority.Normal); }, UiDispatcherPriority.Normal, TestContext.Current.CancellationToken),
            sut.InvokeAsync(() => { order.Add(UiDispatcherPriority.High); }, UiDispatcherPriority.High, TestContext.Current.CancellationToken),
        };

        gate.Set();
        await Task.WhenAll(tasks).WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(
            [UiDispatcherPriority.High, UiDispatcherPriority.Normal, UiDispatcherPriority.Low],
            order);
    }

    private static void ThrowInvalidOperation()
        => throw new InvalidOperationException();
}