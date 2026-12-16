namespace Atc.XamlToolkit.Wpf.Tests.Mvvm;

/// <summary>
/// Interaction&lt;TInput, TOutput&gt; with a real WPF dispatcher: a handler the view registers on the UI thread runs there,
/// also when the view model asks from another thread.
/// </summary>
public sealed class InteractionDispatcherTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task HandleAsync_FromAnotherThread_RunsTheHandlerOnTheUiThreadThatRegisteredIt()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new Interaction<string, bool>();
        Thread? handledOn = null;
        using var registration = await ui.Dispatcher
            .InvokeAsync(() => sut.RegisterHandler(_ =>
            {
                handledOn = Thread.CurrentThread;
                return true;
            }))
            .Task
            .WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Act
        var answer = await Task
            .Run(() => sut.HandleAsync("Delete?", TestContext.Current.CancellationToken), TestContext.Current.CancellationToken)
            .WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(answer);
        Assert.Same(ui.Thread, handledOn);
    }

    [Fact]
    public async Task HandleAsync_FromAnotherThread_WithAnAsyncHandler_ContinuesTheHandlerOnTheUiThread()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var sut = new Interaction<string, bool>();
        var handledOn = new List<Thread>();
        using var registration = await ui.Dispatcher
            .InvokeAsync(() => sut.RegisterHandler(async _ =>
            {
                handledOn.Add(Thread.CurrentThread);
                await Task.Delay(10, TestContext.Current.CancellationToken).ConfigureAwait(true);
                handledOn.Add(Thread.CurrentThread);
                return true;
            }))
            .Task
            .WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Act
        var answer = await Task
            .Run(() => sut.HandleAsync("Delete?", TestContext.Current.CancellationToken), TestContext.Current.CancellationToken)
            .WaitAsync(Timeout, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(answer);
        Assert.Equal(2, handledOn.Count);
        Assert.All(handledOn, thread => Assert.Same(ui.Thread, thread));
    }
}