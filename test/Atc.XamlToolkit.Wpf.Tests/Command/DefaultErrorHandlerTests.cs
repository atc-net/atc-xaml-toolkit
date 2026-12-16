namespace Atc.XamlToolkit.Wpf.Tests.Command;

/// <summary>
/// <see cref="CommandErrorHandler.Default"/> receives the exceptions of the async commands that were given no handler.
/// </summary>
[Collection(nameof(DefaultErrorHandlerGroup))]
public sealed class DefaultErrorHandlerTests
{
    [Fact]
    public void Execute_CommandWithoutAHandler_SendsTheExceptionToTheDefault()
        => WithDefault(defaultHandler =>
        {
            // Arrange
            using var command = new RelayCommandAsync(() => Task.FromException(new InvalidOperationException("boom")));

            // Act
            ((ICommand)command).Execute(parameter: null);

            // Assert
            defaultHandler.Received(1).HandleError(Arg.Is<Exception>(e => e is InvalidOperationException));
            Assert.False(command.IsExecuting);
        });

    [Fact]
    public void Execute_CommandWithAHandler_SendsTheExceptionToThatHandlerOnly()
        => WithDefault(defaultHandler =>
        {
            // Arrange
            var ownHandler = Substitute.For<IErrorHandler>();
            using var command = new RelayCommandAsync(
                () => Task.FromException(new InvalidOperationException("boom")),
                errorHandler: ownHandler);

            // Act
            ((ICommand)command).Execute(parameter: null);

            // Assert
            ownHandler.Received(1).HandleError(Arg.Any<Exception>());
            defaultHandler.DidNotReceive().HandleError(Arg.Any<Exception>());
        });

    [Fact]
    public void Execute_DefaultSetAfterTheCommandWasCreated_IsUsed()
    {
        // Arrange
        using var command = new RelayCommandAsync(() => Task.FromException(new InvalidOperationException("boom")));

        WithDefault(defaultHandler =>
        {
            // Act
            ((ICommand)command).Execute(parameter: null);

            // Assert
            defaultHandler.Received(1).HandleError(Arg.Any<Exception>());
        });
    }

    [Fact]
    public void Execute_RunIsCanceled_DoesNotCallTheDefault()
        => WithDefault(defaultHandler =>
        {
            // Arrange
            using var command = new RelayCommandAsync(_ => Task.FromCanceled(new CancellationToken(canceled: true)));

            // Act
            ((ICommand)command).Execute(parameter: null);

            // Assert
            defaultHandler.DidNotReceive().HandleError(Arg.Any<Exception>());
        });

    [Fact]
    public async Task ExecuteAsync_CommandWithoutAHandler_ThrowsToTheCallerAndDoesNotCallTheDefault()
    {
        var defaultHandler = Substitute.For<IErrorHandler>();
        CommandErrorHandler.Default = defaultHandler;

        try
        {
            // Arrange
            using var command = new RelayCommandAsync(() => Task.FromException(new InvalidOperationException("boom")));

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => command.ExecuteAsync(parameter: null));
            defaultHandler.DidNotReceive().HandleError(Arg.Any<Exception>());
        }
        finally
        {
            CommandErrorHandler.Default = null;
        }
    }

    [Fact]
    public void GenericExecute_CommandWithoutAHandler_SendsTheExceptionToTheDefault()
        => WithDefault(defaultHandler =>
        {
            // Arrange
            using var command = new RelayCommandAsync<int>(_ => Task.FromException(new InvalidOperationException("boom")));

            // Act
            ((ICommand)command).Execute(1);

            // Assert
            defaultHandler.Received(1).HandleError(Arg.Is<Exception>(e => e is InvalidOperationException));
        });

    [Fact]
    public void GenericExecute_ParameterThatCannotBeConverted_SendsTheConversionErrorToTheDefault()
        => WithDefault(defaultHandler =>
        {
            // Arrange
            var executed = false;
            using var command = new RelayCommandAsync<int>(_ =>
            {
                executed = true;
                return Task.CompletedTask;
            });

            // Act
            ((ICommand)command).Execute(ulong.MaxValue);

            // Assert
            Assert.False(executed);
            defaultHandler.Received(1).HandleError(Arg.Is<Exception>(e => e is OverflowException));
        });

    /// <summary>
    /// Sets a recording default for the test, and clears it again.
    /// </summary>
    private static void WithDefault(Action<IErrorHandler> test)
    {
        var defaultHandler = Substitute.For<IErrorHandler>();
        CommandErrorHandler.Default = defaultHandler;

        try
        {
            test(defaultHandler);
        }
        finally
        {
            CommandErrorHandler.Default = null;
        }
    }
}