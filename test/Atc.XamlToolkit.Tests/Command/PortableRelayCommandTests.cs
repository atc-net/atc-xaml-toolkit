namespace Atc.XamlToolkit.Tests.Command;

/// <summary>
/// The portable commands: their execution, and <c>CanExecuteChanged</c> raised on the
/// <see cref="SynchronizationContext"/> of the thread that subscribed.
/// </summary>
public sealed class PortableRelayCommandTests
{
    [Fact]
    public void Execute_RunsTheDelegate()
    {
        // Arrange
        var runs = 0;
        var sut = new PortableRelayCommand(() => runs++);

        // Act
        sut.Execute(parameter: null);

        // Assert
        Assert.Equal(1, runs);
    }

    [Fact]
    public void Execute_ExecutionStatusLogicSaysNo_DoesNotRunTheDelegate()
    {
        // Arrange
        var canRun = false;
        var runs = 0;
        var sut = new PortableRelayCommand(() => runs++, () => canRun);

        // Act
        var before = sut.CanExecute(parameter: null);
        sut.Execute(parameter: null);
        canRun = true;
        var after = sut.CanExecute(parameter: null);
        sut.Execute(parameter: null);

        // Assert
        Assert.False(before);
        Assert.True(after);
        Assert.Equal(1, runs);
    }

    [Fact]
    public void Generic_Execute_PassesTheParameter()
    {
        // Arrange
        var received = 0;
        var sut = new PortableRelayCommand<int>(x => received = x, x => x > 0);

        // Act
        sut.Execute(5);

        // Assert
        Assert.False(sut.CanExecute(0));
        Assert.True(sut.CanExecute(5));
        Assert.Equal(5, received);
    }

    [Fact]
    public void CanExecuteChanged_WithoutExecutionStatusLogic_KeepsNoHandler()
        => QueueSynchronizationContext.With(context: null, () =>
        {
            // Arrange
            var raised = 0;
            var sut = new PortableRelayCommand(() => { });
            sut.CanExecuteChanged += (_, _) => raised++;

            // Act
            sut.RaiseCanExecuteChanged();

            // Assert
            Assert.Equal(0, raised);
        });

    [Fact]
    public void CanExecuteChanged_RaisedOnTheSubscribersThread_RunsAtOnce()
    {
        // Arrange
        var context = new QueueSynchronizationContext();

        QueueSynchronizationContext.With(context, () =>
        {
            var raised = 0;
            var sut = new PortableRelayCommand(() => { }, () => true);
            sut.CanExecuteChanged += (_, _) => raised++;

            // Act
            sut.RaiseCanExecuteChanged();

            // Assert
            Assert.Equal(1, raised);
            Assert.Equal(0, context.PostCount);
        });
    }

    [Fact]
    public void CanExecuteChanged_RaisedFromAnotherThread_IsPostedToTheSubscribersContext()
    {
        // Arrange
        var context = new QueueSynchronizationContext();

        QueueSynchronizationContext.With(context, () =>
        {
            var raisedOn = new List<int>();
            object? sender = null;
            var sut = new PortableRelayCommand(() => { }, () => true);
            sut.CanExecuteChanged += (s, _) =>
            {
                sender = s;
                raisedOn.Add(Environment.CurrentManagedThreadId);
            };

            // Act
            RunOnAnotherThread(sut.RaiseCanExecuteChanged);
            var raisedBeforeTheContextRan = raisedOn.Count;
            context.RunPending();

            // Assert
            Assert.Equal(0, raisedBeforeTheContextRan);
            Assert.Equal(1, context.PostCount);
            Assert.Equal([Environment.CurrentManagedThreadId], raisedOn);
            Assert.Same(sut, sender);
        });
    }

    [Fact]
    public void CanExecuteChanged_SubscriberWithoutAContext_RunsOnTheCallingThread()
        => QueueSynchronizationContext.With(context: null, () =>
        {
            // Arrange
            var raisedOn = new List<int>();
            var sut = new PortableRelayCommand<string>(_ => { }, _ => true);
            sut.CanExecuteChanged += (_, _) => raisedOn.Add(Environment.CurrentManagedThreadId);

            // Act
            var callingThreadId = RunOnAnotherThread(sut.RaiseCanExecuteChanged);

            // Assert
            Assert.Equal([callingThreadId], raisedOn);
        });

    [Fact]
    public void CanExecuteChanged_SubscribersOnTwoThreads_EachRunsOnItsOwnContext()
    {
        // Arrange
        var testContext = new QueueSynchronizationContext();
        var otherContext = new QueueSynchronizationContext();
        var sut = new PortableRelayCommand(() => { }, () => true);
        var testHandlerRuns = 0;
        var otherHandlerRuns = 0;

        QueueSynchronizationContext.With(testContext, () => sut.CanExecuteChanged += (_, _) => testHandlerRuns++);
        RunOnAnotherThread(() => QueueSynchronizationContext.With(otherContext, () => sut.CanExecuteChanged += (_, _) => otherHandlerRuns++));

        QueueSynchronizationContext.With(testContext, () =>
        {
            // Act
            sut.RaiseCanExecuteChanged();
            var otherRunsBeforeItsContextRan = otherHandlerRuns;
            otherContext.RunPending();

            // Assert
            Assert.Equal(1, testHandlerRuns);
            Assert.Equal(0, otherRunsBeforeItsContextRan);
            Assert.Equal(1, otherHandlerRuns);
            Assert.Equal(0, testContext.PostCount);
            Assert.Equal(1, otherContext.PostCount);
        });
    }

    [Fact]
    public void CanExecuteChanged_HandlerRemoved_IsNotRun()
        => QueueSynchronizationContext.With(context: null, () =>
        {
            // Arrange
            var raised = 0;
            var sut = new PortableRelayCommandAsync(() => Task.CompletedTask);
            EventHandler handler = (_, _) => raised++;
            sut.CanExecuteChanged += handler;
            sut.CanExecuteChanged -= handler;

            // Act
            sut.RaiseCanExecuteChanged();

            // Assert
            Assert.Equal(0, raised);
        });

    [Fact]
    public void ExecuteAsync_RunEndsOnAnotherThread_EndsOnTheContextItStartedOn()
    {
        // Arrange
        var context = new QueueSynchronizationContext();
        var testThreadId = Environment.CurrentManagedThreadId;

        QueueSynchronizationContext.With(context, () =>
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var sut = new PortableRelayCommandAsync(() => gate.Task);
            var canExecuteChangedOn = new List<int>();
            var isExecutingChanges = new List<(bool Value, int ThreadId)>();
            sut.CanExecuteChanged += (_, _) => canExecuteChangedOn.Add(Environment.CurrentManagedThreadId);
            sut.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(sut.IsExecuting))
                {
                    isExecutingChanges.Add((sut.IsExecuting, Environment.CurrentManagedThreadId));
                }
            };

            // Act
            var run = sut.ExecuteAsync(parameter: null);
            var isExecutingWhileRunning = sut.IsExecuting;
            var canExecuteWhileRunning = sut.CanExecute(parameter: null);
            RunOnAnotherThread(gate.SetResult);
            context.RunUntil(run);

            // Assert
            Assert.True(run.IsCompletedSuccessfully);
            Assert.True(isExecutingWhileRunning);
            Assert.False(canExecuteWhileRunning);
            Assert.False(sut.IsExecuting);
            Assert.True(sut.CanExecute(parameter: null));
            Assert.Equal([(true, testThreadId), (false, testThreadId)], isExecutingChanges);
            Assert.Equal([testThreadId, testThreadId], canExecuteChangedOn);
        });
    }

    [Fact]
    public void Cancel_RunThatTakesAToken_EndsTheRunWithoutAnError()
        => QueueSynchronizationContext.With(context: null, () =>
        {
            // Arrange
            var errorHandler = Substitute.For<IErrorHandler>();
            using var sut = new PortableRelayCommandAsync(
                cancellationToken => Task.Delay(Timeout.Infinite, cancellationToken),
                errorHandler: errorHandler);

            // Act
            sut.Execute(parameter: null);
            var isExecutingBeforeCancel = sut.IsExecuting;
            sut.Cancel();
            var ended = SpinWait.SpinUntil(() => !sut.IsExecuting, TimeSpan.FromSeconds(10));

            // Assert
            Assert.True(isExecutingBeforeCancel);
            Assert.True(ended);
            errorHandler.DidNotReceive().HandleError(Arg.Any<Exception>());
        });

    [Fact]
    public async Task Generic_ExecuteAsync_PassesTheParameter()
    {
        // Arrange
        string? received = null;
        using var sut = new PortableRelayCommandAsync<string>(
            x =>
            {
                received = x;
                return Task.CompletedTask;
            },
            x => x.Length > 0);

        // Act
        await sut.ExecuteAsync("order");

        // Assert
        Assert.False(sut.CanExecute(string.Empty));
        Assert.Equal("order", received);
    }

    private static int RunOnAnotherThread(Action action)
    {
        var threadId = 0;
        var thread = new Thread(() =>
        {
            threadId = Environment.CurrentManagedThreadId;
            action();
        });

        thread.Start();
        thread.Join();

        return threadId;
    }
}