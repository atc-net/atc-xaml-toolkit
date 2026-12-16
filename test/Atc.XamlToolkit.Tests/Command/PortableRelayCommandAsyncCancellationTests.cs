namespace Atc.XamlToolkit.Tests.Command;

/// <summary>
/// The cancellation state of an asynchronous command (<see cref="IRelayCommandAsync.CanBeCanceled"/>,
/// <see cref="IRelayCommandAsync.IsCancellationRequested"/>) and its <see cref="IRelayCommandAsync.CancelCommand"/>,
/// on the portable commands. The logic is in the base classes every platform's async commands share.
/// </summary>
/// <remarks>
/// The tests run without a <see cref="SynchronizationContext"/>, so a run's continuation runs at once on the thread
/// that completes its task, and the cancel command raises <c>CanExecuteChanged</c> inline.
/// </remarks>
public sealed class PortableRelayCommandAsyncCancellationTests
{
    [Fact]
    public void CanBeCanceled_IsTrueOnlyWhileARunWithATokenIsInProgressAndNotCancelled()
        => QueueSynchronizationContext.With(context: null, () =>
        {
            // Arrange
            var gate = new TaskCompletionSource();
            using var sut = new PortableRelayCommandAsync(_ => gate.Task);
            var before = sut.CanBeCanceled;

            // Act
            var run = sut.ExecuteAsync(parameter: null);
            var whileRunning = sut.CanBeCanceled;
            sut.Cancel();
            var afterCancel = sut.CanBeCanceled;
            gate.SetResult();

            // Assert
            Assert.True(run.IsCompletedSuccessfully);
            Assert.False(before);
            Assert.True(whileRunning);
            Assert.False(afterCancel);
            Assert.False(sut.CanBeCanceled);
        });

    [Fact]
    public void IsCancellationRequested_IsTrueFromCancelUntilTheRunEnds()
        => QueueSynchronizationContext.With(context: null, () =>
        {
            // Arrange
            var gate = new TaskCompletionSource();
            using var sut = new PortableRelayCommandAsync(_ => gate.Task);
            var before = sut.IsCancellationRequested;

            // Act
            var run = sut.ExecuteAsync(parameter: null);
            var whileRunning = sut.IsCancellationRequested;
            sut.Cancel();
            var afterCancel = sut.IsCancellationRequested;
            gate.SetResult();

            // Assert
            Assert.True(run.IsCompletedSuccessfully);
            Assert.False(before);
            Assert.False(whileRunning);
            Assert.True(afterCancel);
            Assert.False(sut.IsCancellationRequested);
        });

    [Fact]
    public void WithoutAToken_CanBeCanceledStaysFalse_AndCancelRaisesNothing()
        => QueueSynchronizationContext.With(context: null, () =>
        {
            // Arrange
            var gate = new TaskCompletionSource();
            using var sut = new PortableRelayCommandAsync(() => gate.Task);
            var raised = new List<string?>();
            sut.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

            // Act
            var run = sut.ExecuteAsync(parameter: null);
            var whileRunning = sut.CanBeCanceled;
            sut.Cancel();
            var afterCancel = sut.IsCancellationRequested;
            gate.SetResult();

            // Assert
            Assert.True(run.IsCompletedSuccessfully);
            Assert.False(whileRunning);
            Assert.False(afterCancel);
            Assert.Equal([nameof(IRelayCommandAsync.IsExecuting), nameof(IRelayCommandAsync.IsExecuting)], raised);
        });

    [Fact]
    public void PropertyChanged_IsRaisedForBoth_WhenARunStartsIsCancelledAndEnds()
        => QueueSynchronizationContext.With(context: null, () =>
        {
            // Arrange
            var gate = new TaskCompletionSource();
            using var sut = new PortableRelayCommandAsync(_ => gate.Task);
            var raised = new List<string>();
            sut.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName is not nameof(IRelayCommandAsync.IsExecuting))
                {
                    raised.Add($"{e.PropertyName} {sut.CanBeCanceled} {sut.IsCancellationRequested}");
                }
            };

            // Act
            var run = sut.ExecuteAsync(parameter: null);
            sut.Cancel();
            gate.SetResult();

            // Assert
            Assert.True(run.IsCompletedSuccessfully);
            Assert.Equal(
                [
                    "CanBeCanceled True False",
                    "IsCancellationRequested True False",
                    "CanBeCanceled False True",
                    "IsCancellationRequested False True",
                    "CanBeCanceled False False",
                    "IsCancellationRequested False False",
                ],
                raised);
        });

    [Fact]
    public void Cancel_WhenNothingRuns_RaisesNothing()
        => QueueSynchronizationContext.With(context: null, () =>
        {
            // Arrange
            using var sut = new PortableRelayCommandAsync(_ => Task.CompletedTask);
            var propertyChanges = 0;
            var canExecuteChanges = 0;
            sut.PropertyChanged += (_, _) => propertyChanges++;
            sut.CancelCommand.CanExecuteChanged += (_, _) => canExecuteChanges++;

            // Act
            sut.Cancel();

            // Assert
            Assert.Equal(0, propertyChanges);
            Assert.Equal(0, canExecuteChanges);
        });

    [Fact]
    public void Cancel_ASecondTime_RaisesNothingMore()
        => QueueSynchronizationContext.With(context: null, () =>
        {
            // Arrange
            var gate = new TaskCompletionSource();
            using var sut = new PortableRelayCommandAsync(_ => gate.Task);
            var run = sut.ExecuteAsync(parameter: null);
            sut.Cancel();
            var propertyChanges = 0;
            sut.PropertyChanged += (_, _) => propertyChanges++;

            // Act
            sut.Cancel();
            var afterSecondCancel = propertyChanges;
            gate.SetResult();

            // Assert
            Assert.True(run.IsCompletedSuccessfully);
            Assert.Equal(0, afterSecondCancel);
        });

    [Fact]
    public void OverlappingRuns_ARunStartedAfterACancel_CanBeCanceled_WhileTheCancelledOneWindsDown()
        => QueueSynchronizationContext.With(context: null, () =>
        {
            // Arrange
            var gates = new Queue<TaskCompletionSource>([new TaskCompletionSource(), new TaskCompletionSource()]);
            var started = new List<TaskCompletionSource>();
            using var sut = new PortableRelayCommandAsync(_ =>
            {
                var gate = gates.Dequeue();
                started.Add(gate);
                return gate.Task;
            });

            // Act
            var first = sut.ExecuteAsync(parameter: null);
            sut.Cancel();
            var second = sut.ExecuteAsync(parameter: null);
            var bothRunning = (sut.CanBeCanceled, sut.IsCancellationRequested);
            started[0].SetResult();
            var secondRunning = (sut.CanBeCanceled, sut.IsCancellationRequested);
            started[1].SetResult();

            // Assert
            Assert.True(first.IsCompletedSuccessfully);
            Assert.True(second.IsCompletedSuccessfully);
            Assert.Equal((true, true), bothRunning);
            Assert.Equal((true, false), secondRunning);
            Assert.Equal((false, false), (sut.CanBeCanceled, sut.IsCancellationRequested));
        });

    [Fact]
    public async Task ARunEndHandlerThatThrows_DoesNotLeaveTheCommandExecuting()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        using var sut = new PortableRelayCommandAsync(_ => gate.Task);
        var throwFromNow = false;
        sut.PropertyChanged += (_, e) =>
        {
            if (throwFromNow && e.PropertyName is nameof(IRelayCommandAsync.CanBeCanceled))
            {
                throw new InvalidOperationException("Handler failure.");
            }
        };

        var run = sut.ExecuteAsync(parameter: null);
        throwFromNow = true;

        // Act
        gate.SetResult();
        var exception = await Record.ExceptionAsync(() => run);

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
        Assert.False(sut.IsExecuting);
        Assert.True(sut.CanExecute(parameter: null));
    }

    [Fact]
    public void CancelCommand_IsOnePortableRelayCommand()
    {
        // Arrange
        using var sut = new PortableRelayCommandAsync(_ => Task.CompletedTask);

        // Act
        var cancelCommand = sut.CancelCommand;

        // Assert
        Assert.IsType<PortableRelayCommand>(cancelCommand);
        Assert.Same(cancelCommand, sut.CancelCommand);
    }

    [Fact]
    public void CancelCommand_CanExecuteFollowsCanBeCanceled_AndExecuteCancelsTheRun()
        => QueueSynchronizationContext.With(context: null, () =>
        {
            // Arrange
            var token = CancellationToken.None;
            var gate = new TaskCompletionSource();
            using var sut = new PortableRelayCommandAsync(t =>
            {
                token = t;
                return gate.Task;
            });
            var cancelCommand = sut.CancelCommand;
            var before = cancelCommand.CanExecute(parameter: null);

            // Act
            var run = sut.ExecuteAsync(parameter: null);
            var whileRunning = cancelCommand.CanExecute(parameter: null);
            cancelCommand.Execute(parameter: null);
            var tokenCancelled = token.IsCancellationRequested;
            var afterCancel = cancelCommand.CanExecute(parameter: null);
            gate.SetResult();

            // Assert
            Assert.True(run.IsCompletedSuccessfully);
            Assert.False(before);
            Assert.True(whileRunning);
            Assert.True(tokenCancelled);
            Assert.False(afterCancel);
            Assert.False(cancelCommand.CanExecute(parameter: null));
        });

    [Fact]
    public void CancelCommand_RaisesCanExecuteChanged_WhenARunStartsIsCancelledAndEnds()
        => QueueSynchronizationContext.With(context: null, () =>
        {
            // Arrange
            var gate = new TaskCompletionSource();
            using var sut = new PortableRelayCommandAsync(_ => gate.Task);
            var cancelCommand = sut.CancelCommand;
            var states = new List<bool>();
            cancelCommand.CanExecuteChanged += (_, _) => states.Add(cancelCommand.CanExecute(parameter: null));

            // Act
            var run = sut.ExecuteAsync(parameter: null);
            sut.Cancel();
            gate.SetResult();

            // Assert
            Assert.True(run.IsCompletedSuccessfully);
            Assert.Equal([true, false, false], states);
        });

    [Fact]
    public void CancelCommand_ARunThatEndsWithoutACancel_RaisesCanExecuteChangedTwice()
        => QueueSynchronizationContext.With(context: null, () =>
        {
            // Arrange
            var gate = new TaskCompletionSource();
            using var sut = new PortableRelayCommandAsync(_ => gate.Task);
            var cancelCommand = sut.CancelCommand;
            var states = new List<bool>();
            cancelCommand.CanExecuteChanged += (_, _) => states.Add(cancelCommand.CanExecute(parameter: null));

            // Act
            var run = sut.ExecuteAsync(parameter: null);
            gate.SetResult();

            // Assert
            Assert.True(run.IsCompletedSuccessfully);
            Assert.Equal([true, false], states);
        });

    [Fact]
    public void Generic_CancellationState_FollowsTheRun()
        => QueueSynchronizationContext.With(context: null, () =>
        {
            // Arrange
            var gate = new TaskCompletionSource();
            using var sut = new PortableRelayCommandAsync<int>((_, _) => gate.Task);
            var cancelCommand = sut.CancelCommand;
            var states = new List<bool>();
            cancelCommand.CanExecuteChanged += (_, _) => states.Add(cancelCommand.CanExecute(parameter: null));

            // Act
            var run = sut.ExecuteAsync(42);
            var whileRunning = (sut.CanBeCanceled, sut.IsCancellationRequested);
            cancelCommand.Execute(parameter: null);
            var afterCancel = (sut.CanBeCanceled, sut.IsCancellationRequested);
            gate.SetResult();

            // Assert
            Assert.True(run.IsCompletedSuccessfully);
            Assert.IsType<PortableRelayCommand>(cancelCommand);
            Assert.Equal((true, false), whileRunning);
            Assert.Equal((false, true), afterCancel);
            Assert.Equal((false, false), (sut.CanBeCanceled, sut.IsCancellationRequested));
            Assert.Equal([true, false, false], states);
        });

    [Fact]
    public void Generic_WithoutAToken_CanBeCanceledStaysFalse()
        => QueueSynchronizationContext.With(context: null, () =>
        {
            // Arrange
            var gate = new TaskCompletionSource();
            using var sut = new PortableRelayCommandAsync<int>(_ => gate.Task);

            // Act
            var run = sut.ExecuteAsync(42);
            var whileRunning = sut.CanBeCanceled;
            sut.Cancel();
            var afterCancel = sut.IsCancellationRequested;
            gate.SetResult();

            // Assert
            Assert.True(run.IsCompletedSuccessfully);
            Assert.False(whileRunning);
            Assert.False(afterCancel);
        });

    [Fact]
    public async Task Generic_ARunEndHandlerThatThrows_DoesNotLeaveTheCommandExecuting()
    {
        // Arrange
        var gate = new TaskCompletionSource();
        using var sut = new PortableRelayCommandAsync<int>((_, _) => gate.Task);
        var throwFromNow = false;
        sut.PropertyChanged += (_, e) =>
        {
            if (throwFromNow && e.PropertyName is nameof(IRelayCommandAsync.CanBeCanceled))
            {
                throw new InvalidOperationException("Handler failure.");
            }
        };

        var run = sut.ExecuteAsync(42);
        throwFromNow = true;

        // Act
        gate.SetResult();
        var exception = await Record.ExceptionAsync(() => run);

        // Assert
        Assert.IsType<InvalidOperationException>(exception);
        Assert.False(sut.IsExecuting);
    }
}