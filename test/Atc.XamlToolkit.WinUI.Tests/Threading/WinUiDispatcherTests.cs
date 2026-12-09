namespace Atc.XamlToolkit.WinUI.Tests.Threading;

public sealed class WinUiDispatcherTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Fact]
    public void Constructor_NullQueue_ThrowsArgumentNullException()
        => Assert.Throws<ArgumentNullException>(() => new WinUiDispatcher(dispatcherQueue: null!));

    [Fact]
    public void Constructor_WithoutAQueueOnTheCurrentThread_ThrowsInvalidOperationException()
    {
        // Arrange
        Assert.Null(DispatcherQueue.GetForCurrentThread());

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => new WinUiDispatcher());
    }

    [Fact]
    public void Constructor_OnTheUiThread_UsesItsQueue()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();
        var sut = ui.Run(() => new WinUiDispatcher());
        Thread? ranOn = null;

        // Act
        sut.Invoke(() => { ranOn = Thread.CurrentThread; });

        // Assert
        Assert.Same(ui.Thread, ranOn);
    }

    [Fact]
    public void CheckAccess_FromAnotherThread_ReturnsFalse()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();
        var sut = new WinUiDispatcher(ui.Queue);

        // Act & Assert
        Assert.False(sut.CheckAccess());
    }

    [Fact]
    public void CheckAccess_OnTheUiThread_ReturnsTrue()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();
        var sut = new WinUiDispatcher(ui.Queue);

        // Act
        var actual = ui.Run(sut.CheckAccess);

        // Assert
        Assert.True(actual);
    }

    [Fact]
    public void Invoke_FromAnotherThread_RunsOnTheUiThreadAndWaits()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();
        var sut = new WinUiDispatcher(ui.Queue);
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
        using var ui = new DispatcherQueueThread();
        var sut = new WinUiDispatcher(ui.Queue);

        // Act
        var actual = sut.Invoke(() => Thread.CurrentThread);

        // Assert
        Assert.Same(ui.Thread, actual);
    }

    [Fact]
    public void Invoke_FromAnotherThread_ActionThrows_ThrowsToTheCaller()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();
        var sut = new WinUiDispatcher(ui.Queue);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => sut.Invoke(ThrowInvalidOperation));
    }

    [Fact]
    public async Task InvokeAsync_FromAnotherThread_RunsOnTheUiThread()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();
        var sut = new WinUiDispatcher(ui.Queue);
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
        using var ui = new DispatcherQueueThread();
        var sut = new WinUiDispatcher(ui.Queue);

        // Act
        var task = sut.InvokeAsync(ThrowInvalidOperation, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => task.WaitAsync(Timeout, TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Invoke_OnTheUiThread_RunsBeforeReturningAndBeforeWorkQueuedEarlier()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();
        var sut = new WinUiDispatcher(ui.Queue);

        // Act - a nested message loop would run the queued work first
        var steps = ui.Run(() =>
        {
            var list = new List<string>();
            ui.Queue.TryEnqueue(() => list.Add("queued"));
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
        using var ui = new DispatcherQueueThread();
        var sut = new WinUiDispatcher(ui.Queue);

        // Act
        var ranBeforeReturning = ui.Run(() =>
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
        using var ui = new DispatcherQueueThread();
        var sut = new WinUiDispatcher(ui.Queue);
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
        using var ui = new DispatcherQueueThread();
        var sut = new WinUiDispatcher(ui.Queue);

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
        using var ui = new DispatcherQueueThread();
        var sut = new WinUiDispatcher(ui.Queue);
        using var cts = new CancellationTokenSource();
        var ran = false;
        using var gate = ui.Block();

        // Act
        var task = sut.InvokeAsync(() => { ran = true; }, cancellationToken: cts.Token);
        await cts.CancelAsync();
        var cancelledWhileQueued = task.IsCanceled;
        gate.Set();
        await ui.Run(() => Task.CompletedTask);

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task.WaitAsync(Timeout, TestContext.Current.CancellationToken));
        Assert.True(cancelledWhileQueued);
        Assert.False(ran);
    }

    [Fact]
    public async Task InvokeAsync_QueuedWhenTheQueueShutsDown_StillRunsOnce()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();
        var sut = new WinUiDispatcher(ui.Queue);
        var runs = 0;
        using var gate = ui.Block();

        // Act
        var task = sut.InvokeAsync(() => { Interlocked.Increment(ref runs); }, cancellationToken: TestContext.Current.CancellationToken);
        var shutdown = ui.ShutdownAsync();
        gate.Set();
        await shutdown.WaitAsync(Timeout, TestContext.Current.CancellationToken);
        await task.WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(task.IsCompletedSuccessfully);
        Assert.Equal(1, runs);
    }

    [Fact]
    public async Task AfterTheQueueShutDown_RunsOnTheCallingThread()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();
        var sut = new WinUiDispatcher(ui.Queue);
        await ui.ShutdownAsync().WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Act - from a thread pool thread: the shutdown completes on the queue thread, where
        // HasThreadAccess stays true, so the work would run inline before the queue is asked.
        var (callingThread, task, ranOn) = await Task.Run(
            () =>
            {
                Assert.False(ui.Queue.HasThreadAccess);
                Thread? ranOnThread = null;
                var invoked = sut.InvokeAsync(() => { ranOnThread = Thread.CurrentThread; }, cancellationToken: TestContext.Current.CancellationToken);
                return (Thread.CurrentThread, invoked, ranOnThread);
            },
            TestContext.Current.CancellationToken);

        // Assert
        Assert.True(task.IsCompletedSuccessfully);
        Assert.Same(callingThread, ranOn);
    }

    [Fact]
    public async Task Post_OnTheUiThread_QueuesTheWork()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();
        var sut = new WinUiDispatcher(ui.Queue);
        var ran = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        // Act
        var ranBeforeReturning = ui.Run(() =>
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
        using var ui = new DispatcherQueueThread();
        var errorHandler = new RecordingErrorHandler();
        var sut = new WinUiDispatcher(ui.Queue, errorHandler);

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
        using var ui = new DispatcherQueueThread();
        var errorHandler = new RecordingErrorHandler();
        var sut = new WinUiDispatcher(ui.Queue, errorHandler);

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
    public async Task Priority_QueuedWorkRunsHighThenNormalThenLow()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();
        var sut = new WinUiDispatcher(ui.Queue);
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