namespace Atc.XamlToolkit.Avalonia.Tests.Command;

/// <summary>
/// Each run of an async command has a token source of its own; Cancel reaches every run in progress,
/// also after Dispose.
/// </summary>
public sealed class RelayCommandAsyncTokenSourceTests
{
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
}