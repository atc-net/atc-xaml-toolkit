namespace Atc.XamlToolkit.Avalonia.Tests.Command;

// The protected cancellationTokenSource field is public API for a class that derives from an async command:
// it holds the token source of the latest run that is in progress, and is null once no run is.
public sealed class RelayCommandAsyncTokenSourceTests
{
    [Fact]
    public async Task RelayCommandAsync_ProtectedTokenSource_IsTheLatestRunsWhileItRuns_AndNullAfterwards()
    {
        // Arrange
        var release = new TaskCompletionSource();
        CancellationToken runToken = default;
        using var command = new InspectableCommand(
            async cancellationToken =>
            {
                runToken = cancellationToken;
                await release.Task;
            });

        // Act
        var run = command.ExecuteAsync(parameter: null);
        var tokenWhileRunning = command.LatestTokenSource?.Token;
        release.SetResult();
        await run;

        // Assert
        Assert.NotNull(tokenWhileRunning);
        Assert.Equal(runToken, tokenWhileRunning.Value);
        Assert.Null(command.LatestTokenSource);
    }

    [Fact]
    public async Task RelayCommandAsyncOfT_ProtectedTokenSource_IsTheLatestRunsWhileItRuns_AndNullAfterwards()
    {
        // Arrange
        var release = new TaskCompletionSource();
        CancellationToken runToken = default;
        using var command = new InspectableCommandOfT(
            async (_, cancellationToken) =>
            {
                runToken = cancellationToken;
                await release.Task;
            });

        // Act
        var run = command.ExecuteAsync(1);
        var tokenWhileRunning = command.LatestTokenSource?.Token;
        release.SetResult();
        await run;

        // Assert
        Assert.NotNull(tokenWhileRunning);
        Assert.Equal(runToken, tokenWhileRunning.Value);
        Assert.Null(command.LatestTokenSource);
    }

    [Fact]
    public async Task RelayCommandAsync_CancelWithTwoRuns_CancelsBoth_AndDisposeDuringARun_LeavesItCancellable()
    {
        // Arrange
        var tokens = new List<CancellationToken>();
        using var command = new RelayCommandAsync(
            async cancellationToken =>
            {
                tokens.Add(cancellationToken);
                await Task.Delay(Timeout.Infinite, cancellationToken);
            });

        var first = command.ExecuteAsync(parameter: null);
        var second = command.ExecuteAsync(parameter: null);

        // Act
        command.Dispose();
        command.Cancel();

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => second);
        Assert.Equal(2, tokens.Count);
        Assert.All(tokens, token => Assert.True(token.IsCancellationRequested));
        Assert.False(command.IsExecuting);
    }

    private sealed class InspectableCommand(Func<CancellationToken, Task> execute)
        : RelayCommandAsync(execute)
    {
        public CancellationTokenSource? LatestTokenSource
            => cancellationTokenSource;
    }

    private sealed class InspectableCommandOfT(Func<int, CancellationToken, Task> execute)
        : RelayCommandAsync<int>(execute)
    {
        public CancellationTokenSource? LatestTokenSource
            => cancellationTokenSource;
    }
}