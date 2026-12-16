namespace Atc.XamlToolkit.WinUI.Tests.Extensions;

public sealed class DispatcherQueueExtensionsTests
{
    private const int TestTimeout = 30_000;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Fact]
    public void InvokeIfRequired_OnTheUiThread_RunsBeforeReturningAndReturnsTrue()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();

        // Act
        var ranBeforeReturning = ui.Run(() =>
        {
            var ran = false;
            var result = ui.Queue.InvokeIfRequired(() => { ran = true; });
            return (ran, result);
        });

        // Assert
        Assert.True(ranBeforeReturning.ran);
        Assert.True(ranBeforeReturning.result);
    }

    [Fact(Timeout = TestTimeout)]
    public async Task InvokeIfRequired_FromAnotherThread_ReturnsTrueWithoutWaitingAndRunsOnTheUiThread()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();
        using var gate = ui.Block();
        var ranOn = new TaskCompletionSource<Thread>(TaskCreationOptions.RunContinuationsAsynchronously);

        // Act
        var queued = ui.Queue.InvokeIfRequired(() => ranOn.SetResult(Thread.CurrentThread));
        var ranBeforeReturning = ranOn.Task.IsCompleted;
        gate.Set();
        var thread = await ranOn.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(queued);
        Assert.False(ranBeforeReturning);
        Assert.Same(ui.Thread, thread);
    }

    [Fact(Timeout = TestTimeout)]
    public async Task InvokeIfRequired_AfterTheQueueShutDown_ReturnsFalseAndDoesNotRunTheAction()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();
        await ShutDownAsync(ui);
        var ran = false;

        // Act
        var queued = await Task.Run(
            () =>
            {
                Assert.False(ui.Queue.HasThreadAccess);
                return ui.Queue.InvokeIfRequired(() => { ran = true; });
            },
            TestContext.Current.CancellationToken);

        // Assert
        Assert.False(queued);
        Assert.False(ran);
    }

    [Fact]
    public void InvokeAsyncIfRequired_OnTheUiThread_RunsBeforeReturning()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();

        // Act
        var (ranBeforeReturning, completed) = ui.Run(() =>
        {
            var ran = false;
            var task = ui.Queue.InvokeAsyncIfRequired(() => { ran = true; });
            return (ran, task.IsCompletedSuccessfully);
        });

        // Assert
        Assert.True(ranBeforeReturning);
        Assert.True(completed);
    }

    [Fact(Timeout = TestTimeout)]
    public async Task InvokeAsyncIfRequired_FromAnotherThread_RunsOnTheUiThread()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();
        Thread? ranOn = null;

        // Act
        await WaitOffTheUiThreadAsync(ui.Queue.InvokeAsyncIfRequired(() => { ranOn = Thread.CurrentThread; }), TestContext.Current.CancellationToken);

        // Assert
        Assert.Same(ui.Thread, ranOn);
    }

    [Fact(Timeout = TestTimeout)]
    public async Task InvokeAsyncIfRequired_AwaitedFromAnotherThread_TheCallerGoesOnOffTheUiThread()
    {
        // Arrange - the UI thread is busy until the caller awaits, so the task is still running then
        using var ui = new DispatcherQueueThread();
        using var gate = ui.Block();

        // Act
        var continuedOn = AwaitAndGetThreadAsync(ui.Queue.InvokeAsyncIfRequired(() => { }));
        gate.Set();
        var thread = await continuedOn.WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotSame(ui.Thread, thread);
    }

    [Fact(Timeout = TestTimeout)]
    public async Task InvokeAsyncIfRequired_FromAnotherThread_ActionThrows_FaultsTheTask()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();

        // Act
        var task = ui.Queue.InvokeAsyncIfRequired(() => throw new InvalidOperationException("boom"));

        // Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => WaitOffTheUiThreadAsync(task, TestContext.Current.CancellationToken));
        Assert.Equal("boom", exception.Message);
    }

    [Fact(Timeout = TestTimeout)]
    public async Task InvokeAsyncIfRequired_AfterTheQueueShutDown_CancelsTheTaskWithoutRunningTheAction()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();
        await ShutDownAsync(ui);
        var ran = false;

        // Act
        var task = Task.CompletedTask;
        await Task.Run(
            () =>
            {
                Assert.False(ui.Queue.HasThreadAccess);
                task = ui.Queue.InvokeAsyncIfRequired(() => { ran = true; });
            },
            TestContext.Current.CancellationToken);

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => WaitOffTheUiThreadAsync(task, TestContext.Current.CancellationToken));
        Assert.True(task.IsCanceled);
        Assert.False(ran);
    }

    [Fact]
    public void BeginInvokeIfRequired_OnTheUiThread_RunsBeforeReturning()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();

        // Act
        var (ranBeforeReturning, completed) = ui.Run(() =>
        {
            var ran = false;
            var task = ui.Queue.BeginInvokeIfRequired(() => { ran = true; });
            return (ran, task.IsCompletedSuccessfully);
        });

        // Assert
        Assert.True(ranBeforeReturning);
        Assert.True(completed);
    }

    [Fact(Timeout = TestTimeout)]
    public async Task BeginInvokeIfRequired_FromAnotherThread_RunsOnTheUiThread()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();
        Thread? ranOn = null;

        // Act
        await WaitOffTheUiThreadAsync(ui.Queue.BeginInvokeIfRequired(() => { ranOn = Thread.CurrentThread; }), TestContext.Current.CancellationToken);

        // Assert
        Assert.Same(ui.Thread, ranOn);
    }

    [Fact(Timeout = TestTimeout)]
    public async Task BeginInvokeIfRequired_AwaitedFromAnotherThread_TheCallerGoesOnOffTheUiThread()
    {
        // Arrange - the UI thread is busy until the caller awaits, so the task is still running then
        using var ui = new DispatcherQueueThread();
        using var gate = ui.Block();

        // Act
        var continuedOn = AwaitAndGetThreadAsync(ui.Queue.BeginInvokeIfRequired(() => { }));
        gate.Set();
        var thread = await continuedOn.WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotSame(ui.Thread, thread);
    }

    [Fact(Timeout = TestTimeout)]
    public async Task BeginInvokeIfRequired_FromAnotherThread_ActionThrows_FaultsTheTask()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();

        // Act
        var task = ui.Queue.BeginInvokeIfRequired(() => throw new InvalidOperationException("boom"));

        // Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => WaitOffTheUiThreadAsync(task, TestContext.Current.CancellationToken));
        Assert.Equal("boom", exception.Message);
    }

    [Fact(Timeout = TestTimeout)]
    public async Task BeginInvokeIfRequired_AfterTheQueueShutDown_CancelsTheTaskWithoutRunningTheAction()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();
        await ShutDownAsync(ui);
        var ran = false;

        // Act
        var task = Task.CompletedTask;
        await Task.Run(
            () =>
            {
                Assert.False(ui.Queue.HasThreadAccess);
                task = ui.Queue.BeginInvokeIfRequired(() => { ran = true; });
            },
            TestContext.Current.CancellationToken);

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => WaitOffTheUiThreadAsync(task, TestContext.Current.CancellationToken));
        Assert.True(task.IsCanceled);
        Assert.False(ran);
    }

    /// <summary>
    /// Awaits the task as a caller without a synchronization context does, and tells which thread
    /// the caller went on on.
    /// </summary>
    private static async Task<Thread> AwaitAndGetThreadAsync(Task task)
    {
        await task;
        var thread = Thread.CurrentThread;

        // Leave the UI thread before the test goes on, also when the check fails.
        await Task.Yield();
        return thread;
    }

    /// <summary>
    /// A task that completes on the UI thread, such as the shutdown, resumes an awaiting caller
    /// without a synchronization context there; disposing the queue thread there would deadlock.
    /// </summary>
    private static async Task WaitOffTheUiThreadAsync(
        Task task,
        CancellationToken cancellationToken)
    {
        try
        {
            await task.WaitAsync(Timeout, cancellationToken);
        }
        finally
        {
            // Without a synchronization context, Task.Yield goes on on the thread pool.
            await Task.Yield();
        }
    }

    /// <summary>
    /// The shutdown completes on the queue thread, where HasThreadAccess stays true afterwards.
    /// </summary>
    private static Task ShutDownAsync(DispatcherQueueThread ui)
        => WaitOffTheUiThreadAsync(ui.ShutdownAsync(), TestContext.Current.CancellationToken);
}