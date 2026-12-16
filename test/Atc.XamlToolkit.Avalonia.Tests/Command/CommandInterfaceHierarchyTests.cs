namespace Atc.XamlToolkit.Avalonia.Tests.Command;

/// <summary>
/// Every command is an IRelayCommand, and every async command an IRelayCommandAsync,
/// so a list of either can hold the generic commands too.
/// </summary>
public sealed class CommandInterfaceHierarchyTests
{
    [Fact]
    public void RelayCommandOfT_CanBeHeldAsAnIRelayCommand()
    {
        // Arrange
        var raised = 0;
        var command = new RelayCommand<int>(_ => { });
        command.CanExecuteChanged += (_, _) => raised++;
        var commands = new List<IRelayCommand> { new RelayCommand(() => { }), command };

        // Act
        commands[1].RaiseCanExecuteChanged();

        // Assert
        Assert.Equal(1, raised);
    }

    [Fact]
    public void RelayCommandAsyncOfT_CanBeHeldAsAnIRelayCommandOfT()
    {
        // Arrange
        using var command = new RelayCommandAsync<int>(_ => Task.CompletedTask);

        // Act
        IRelayCommand<int> asSync = command;

        // Assert
        Assert.True(asSync.CanExecute(1));
    }

    [Fact]
    public void RelayCommandOfObject_CanBeHeldAsAnIRelayCommandOfAMoreSpecificType()
    {
        // Arrange
        var command = new RelayCommand<object>(_ => { });

        // Act
        IRelayCommand<string> asString = command;

        // Assert
        Assert.Same(command, asString);
    }

    [Fact]
    public async Task RelayCommandAsyncOfT_HeldAsAnIRelayCommandAsync_ReportsIsExecutingWhileItRuns()
    {
        // Arrange
        var release = new TaskCompletionSource();
        using var command = new RelayCommandAsync<int>(_ => release.Task);
        IRelayCommandAsync asAsync = command;

        // Act
        var run = command.ExecuteAsync(1);
        var whileRunning = asAsync.IsExecuting;
        release.SetResult();
        await run;

        // Assert
        Assert.True(whileRunning);
        Assert.False(asAsync.IsExecuting);
    }

    [Fact]
    public async Task RelayCommandAsyncOfT_HeldAsAnIRelayCommandAsync_CancelCancelsTheRun()
    {
        // Arrange
        var started = new TaskCompletionSource();
        using var command = new RelayCommandAsync<int>(
            async (_, cancellationToken) =>
            {
                started.SetResult();
                await Task.Delay(Timeout.Infinite, cancellationToken);
            });
        IRelayCommandAsync asAsync = command;

        // Act
        var run = command.ExecuteAsync(1);
        await started.Task;
        asAsync.Cancel();

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
    }

    [Theory]
    [InlineData(7, 7)]
    [InlineData("42", 42)]
    [InlineData(null, 0)]
    public async Task RelayCommandAsyncOfT_ExecuteAsyncThroughIRelayCommandAsync_ConvertsTheParameterLikeExecute(
        object? parameter,
        int expected)
    {
        // Arrange
        int? received = null;
        using var command = new RelayCommandAsync<int>(
            value =>
            {
                received = value;
                return Task.CompletedTask;
            });
        IRelayCommandAsync asAsync = command;

        // Act
        await asAsync.ExecuteAsync(parameter);

        // Assert
        Assert.Equal(expected, received);
    }

    [Fact]
    public async Task RelayCommandAsyncOfT_ExecuteAsyncThroughIRelayCommandAsync_WithNull_PassesNullToAReferenceType()
    {
        // Arrange
        var received = "not called";
        using var command = new RelayCommandAsync<string?>(
            value =>
            {
                received = value;
                return Task.CompletedTask;
            });
        IRelayCommandAsync asAsync = command;

        // Act
        await asAsync.ExecuteAsync(parameter: null);

        // Assert
        Assert.Null(received);
    }

    [Fact]
    public async Task RelayCommandAsyncOfT_ExecuteAsyncThroughIRelayCommandAsync_WithAParameterThatIsNotT_ThrowsAndDoesNotRun()
    {
        // Arrange
        var calls = 0;
        using var command = new RelayCommandAsync<int>(
            _ =>
            {
                calls++;
                return Task.CompletedTask;
            });
        IRelayCommandAsync asAsync = command;

        // Act
        var exception = await Record.ExceptionAsync(() => asAsync.ExecuteAsync(new object()));

        // Assert
        Assert.IsType<ArgumentException>(exception);
        Assert.Equal(0, calls);
    }
}