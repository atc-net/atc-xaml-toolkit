namespace Atc.XamlToolkit.Wpf.Tests.Command;

/// <summary>
/// A WPF button bound to the portable commands of the core package, which a view-model library without a
/// platform package uses: the button follows the command on its own thread.
/// </summary>
public sealed class PortableRelayCommandTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task Button_CanExecuteChangedRaisedFromAWorker_IsEnabledFollowsOnTheUiThread()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var canRun = false;
        var command = new PortableRelayCommand(() => { }, () => Volatile.Read(ref canRun));
        var button = await ui.Dispatcher.InvokeAsync(() => new System.Windows.Controls.Button { Command = command });
        var enabledBefore = await ui.Dispatcher.InvokeAsync(() => button.IsEnabled);

        // Act
        Volatile.Write(ref canRun, true);
        await Task.Run(command.RaiseCanExecuteChanged, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(enabledBefore);
        Assert.True(await WaitForAsync(ui, () => button.IsEnabled), "The button was not enabled.");
    }

    [Fact]
    public async Task Button_AsyncCommandRunEndsOnAWorker_IsDisabledWhileItRunsAndEnabledAfter()
    {
        // Arrange
        using var ui = new DispatcherThread();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var command = new PortableRelayCommandAsync(async () => await gate.Task.ConfigureAwait(false));
        var button = await ui.Dispatcher.InvokeAsync(() => new System.Windows.Controls.Button { Command = command });

        // Act
        await ui.Dispatcher.InvokeAsync(() => ((ICommand)command).Execute(parameter: null));
        var enabledWhileRunning = await ui.Dispatcher.InvokeAsync(() => button.IsEnabled);
        await Task.Run(gate.SetResult, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(enabledWhileRunning);
        Assert.True(await WaitForAsync(ui, () => button.IsEnabled && !command.IsExecuting), "The button was not enabled after the run.");
    }

    /// <summary>
    /// Asks the UI thread until the condition holds, as the raise is queued there.
    /// </summary>
    private static async Task<bool> WaitForAsync(
        DispatcherThread ui,
        Func<bool> condition)
    {
        var deadline = DateTime.UtcNow + Timeout;

        while (DateTime.UtcNow < deadline)
        {
            if (await ui.Dispatcher.InvokeAsync(condition))
            {
                return true;
            }

            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        return false;
    }
}