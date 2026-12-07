namespace Atc.XamlToolkit.Tests.Threading;

public sealed class InlineUiDispatcherTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Fact]
    public void CheckAccess_ReturnsTrue()
        => Assert.True(new InlineUiDispatcher().CheckAccess());

    [Fact]
    public void Invoke_RunsTheActionBeforeReturning()
    {
        // Arrange
        var sut = new InlineUiDispatcher();
        var ran = false;

        // Act
        sut.Invoke(() => { ran = true; });

        // Assert
        Assert.True(ran);
    }

    [Fact]
    public void Invoke_Func_ReturnsTheResult()
        => Assert.Equal(42, new InlineUiDispatcher().Invoke(() => 42));

    [Fact]
    public void Invoke_ActionThrows_ThrowsToTheCaller()
    {
        // Arrange
        var sut = new InlineUiDispatcher();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => sut.Invoke(ThrowInvalidOperation));
    }

    [Fact]
    public void InvokeAsync_Action_RunsBeforeReturningAndCompletes()
    {
        // Arrange
        var sut = new InlineUiDispatcher();
        var ran = false;

        // Act
        var task = sut.InvokeAsync(() => { ran = true; }, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.True(ran);
        Assert.True(task.IsCompletedSuccessfully);
    }

    [Fact]
    public void InvokeAsync_ActionThrows_FaultsTheTaskInsteadOfThrowing()
    {
        // Arrange
        var sut = new InlineUiDispatcher();

        // Act
        var task = sut.InvokeAsync(ThrowInvalidOperation, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.True(task.IsFaulted);
        Assert.IsType<InvalidOperationException>(task.Exception!.InnerException);
    }

    [Fact]
    public void InvokeAsync_CancelledToken_DoesNotRunTheWorkAndCancelsTheTask()
    {
        // Arrange
        var sut = new InlineUiDispatcher();
        var ran = false;
        var cancelled = new CancellationToken(canceled: true);

        // Act
        var task = sut.InvokeAsync(() => { ran = true; }, cancellationToken: cancelled);

        // Assert
        Assert.False(ran);
        Assert.True(task.IsCanceled);
    }

    [Fact]
    public void InvokeAsync_OfTask_CancelledToken_DoesNotRunTheWorkAndCancelsTheTask()
    {
        // Arrange
        var sut = new InlineUiDispatcher();
        var ran = false;
        var cancelled = new CancellationToken(canceled: true);

        // Act
        var task = sut.InvokeAsync(
            () =>
            {
                ran = true;
                return Task.CompletedTask;
            },
            cancellationToken: cancelled);

        // Assert
        Assert.False(ran);
        Assert.True(task.IsCanceled);
    }

    [Fact]
    public async Task InvokeAsync_Func_ReturnsTheResult()
    {
        // Arrange
        var sut = new InlineUiDispatcher();

        // Act
        var result = await sut.InvokeAsync(() => 42, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(42, result);
    }

    [Fact]
    public async Task InvokeAsync_FuncOfTask_CompletesWhenTheReturnedTaskCompletes()
    {
        // Arrange
        var sut = new InlineUiDispatcher();
        var work = new TaskCompletionSource();

        // Act
        var task = sut.InvokeAsync(() => work.Task, cancellationToken: TestContext.Current.CancellationToken);
        var completedBefore = task.IsCompleted;
        work.SetResult();
        await task.WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(completedBefore);
        Assert.True(task.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task InvokeAsync_FuncOfTaskOfT_ReturnsTheResultOfTheTask()
    {
        // Arrange
        var sut = new InlineUiDispatcher();

        // Act
        int result = await sut.InvokeAsync(() => Task.FromResult(42), cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(42, result);
    }

    [Fact]
    public void InvokeAsync_FuncOfTaskThrowsBeforeReturningATask_FaultsTheTask()
    {
        // Arrange
        var sut = new InlineUiDispatcher();

        // Act
        var task = sut.InvokeAsync(new Func<Task>(() => throw new InvalidOperationException()), cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        Assert.True(task.IsFaulted);
        Assert.IsType<InvalidOperationException>(task.Exception!.InnerException);
    }

    [Fact]
    public void InvokeAsync_NullAction_ThrowsArgumentNullException()
    {
        // Arrange
        var sut = new InlineUiDispatcher();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => { _ = sut.InvokeAsync((Action)null!, cancellationToken: TestContext.Current.CancellationToken); });
    }

    [Fact]
    public void Post_RunsTheActionInline()
    {
        // Arrange
        var sut = new InlineUiDispatcher();
        var ran = false;

        // Act
        sut.Post(() => { ran = true; });

        // Assert
        Assert.True(ran);
    }

    [Fact]
    public async Task Post_ActionThrows_WithErrorHandler_ReportsTheException()
    {
        // Arrange
        var errorHandler = new RecordingErrorHandler();
        var sut = new InlineUiDispatcher(errorHandler);

        // Act
        sut.Post(ThrowInvalidOperation);
        var reported = await errorHandler.FirstError.WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.IsType<InvalidOperationException>(reported);
    }

    [Fact]
    public void Post_ActionThrows_WithoutErrorHandler_ThrowsToTheCaller()
    {
        // Arrange
        var sut = new InlineUiDispatcher();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => sut.Post(ThrowInvalidOperation));
    }

    [Fact]
    public async Task Post_AsyncWorkThatFailsAfterAnAwait_WithErrorHandler_ReportsTheException()
    {
        // Arrange
        var errorHandler = new RecordingErrorHandler();
        var sut = new InlineUiDispatcher(errorHandler);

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
    public void Post_AsyncWorkThatFailsBeforeAnAwait_WithoutErrorHandler_ThrowsToTheCaller()
    {
        // Arrange
        var sut = new InlineUiDispatcher();

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => sut.Post(() => Task.FromException(new InvalidOperationException())));
    }

    private static void ThrowInvalidOperation()
        => throw new InvalidOperationException();
}