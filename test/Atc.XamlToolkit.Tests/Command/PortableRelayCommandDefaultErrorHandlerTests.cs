namespace Atc.XamlToolkit.Tests.Command;

/// <summary>
/// <see cref="CommandErrorHandler.Default"/> receives the exceptions of the portable async commands that were
/// given no handler, as it does for the platform commands.
/// </summary>
[Collection(nameof(DefaultErrorHandlerGroup))]
public sealed class PortableRelayCommandDefaultErrorHandlerTests
{
    [Fact]
    public void Execute_CommandWithoutAHandler_SendsTheExceptionToTheDefault()
        => WithDefault(defaultHandler =>
        {
            // Arrange
            using var sut = new PortableRelayCommandAsync(() => Task.FromException(new InvalidOperationException("boom")));

            // Act
            sut.Execute(parameter: null);

            // Assert
            defaultHandler.Received(1).HandleError(Arg.Is<Exception>(e => e is InvalidOperationException));
            Assert.False(sut.IsExecuting);
        });

    [Fact]
    public void Generic_Execute_CommandWithAHandler_SendsTheExceptionToThatHandlerOnly()
        => WithDefault(defaultHandler =>
        {
            // Arrange
            var ownHandler = Substitute.For<IErrorHandler>();
            using var sut = new PortableRelayCommandAsync<int>(
                _ => Task.FromException(new InvalidOperationException("boom")),
                errorHandler: ownHandler);

            // Act
            sut.Execute(1);

            // Assert
            ownHandler.Received(1).HandleError(Arg.Any<Exception>());
            defaultHandler.DidNotReceive().HandleError(Arg.Any<Exception>());
        });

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