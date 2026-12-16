namespace Atc.XamlToolkit.WinUI.Tests.Command;

/// <summary>
/// RaiseCanExecuteChanged called on a worker thread, as a [NotifyCanExecuteChangedFor] setter set from
/// a background callback does, or the end of an ExecuteAsync awaited on a worker.
/// </summary>
[SuppressMessage("Design", "CA1030:Use events where appropriate", Justification = "The test names name the method under test.")]
public sealed class CanExecuteChangedThreadTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Theory]
    [MemberData(nameof(CommandTypes))]
    public async Task RaiseCanExecuteChanged_FromAWorkerThread_RaisesTheEventOnTheSubscribersThread(
        string commandType)
    {
        // Arrange
        using var ui = new DispatcherQueueThread();
        using var raised = new ManualResetEventSlim();
        Thread? raisedOn = null;

        var (command, raise) = CreateCommand(commandType);
        ui.Run(() =>
        {
            command.CanExecuteChanged += (_, _) =>
            {
                raisedOn = Thread.CurrentThread;
                raised.Set();
            };

            return true;
        });

        // Act
        await Task.Run(raise, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(raised.Wait(Timeout, TestContext.Current.CancellationToken), "CanExecuteChanged was not raised.");
        Assert.Same(ui.Thread, raisedOn);
    }

    [Fact]
    public void RaiseCanExecuteChanged_OnTheSubscribersThread_RaisesTheEventBeforeReturning()
    {
        // Arrange
        using var ui = new DispatcherQueueThread();
        var command = new RelayCommand(() => { }, () => true);

        // Act
        var raisedBeforeReturning = ui.Run(() =>
        {
            var raised = false;
            command.CanExecuteChanged += (_, _) => raised = true;
            command.RaiseCanExecuteChanged();
            return raised;
        });

        // Assert
        Assert.True(raisedBeforeReturning);
    }

    [Fact]
    public async Task RaiseCanExecuteChanged_FromAWorkerThread_WhenTheSubscribersQueueHasShutDown_RaisesTheEventOnTheCallingThread()
    {
        // Arrange
        var command = new RelayCommand(() => { }, () => true);
        var raised = 0;

        using (var ui = new DispatcherQueueThread())
        {
            ui.Run(() =>
            {
                command.CanExecuteChanged += (_, _) => Interlocked.Increment(ref raised);
                return true;
            });
        }

        // Act
        await Task.Run(command.RaiseCanExecuteChanged, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(1, raised);
    }

    public static TheoryData<string> CommandTypes
        => new()
        {
            nameof(RelayCommand),
            "RelayCommand<T>",
            nameof(RelayCommandAsync),
            "RelayCommandAsync<T>",
        };

    /// <summary>
    /// A command whose CanExecute is set, so it has handlers to raise, and its RaiseCanExecuteChanged.
    /// </summary>
    [SuppressMessage("Reliability", "CA2000:Dispose objects before losing scope", Justification = "The async commands own nothing to dispose until they run.")]
    private static (ICommand Command, Action Raise) CreateCommand(
        string commandType)
    {
        switch (commandType)
        {
            case nameof(RelayCommand):
            {
                var command = new RelayCommand(() => { }, () => true);
                return (command, command.RaiseCanExecuteChanged);
            }

            case "RelayCommand<T>":
            {
                var command = new RelayCommand<int>(_ => { }, _ => true);
                return (command, command.RaiseCanExecuteChanged);
            }

            case nameof(RelayCommandAsync):
            {
                var command = new RelayCommandAsync(() => Task.CompletedTask, () => true);
                return (command, command.RaiseCanExecuteChanged);
            }

            default:
            {
                var command = new RelayCommandAsync<int>(_ => Task.CompletedTask, _ => true);
                return (command, command.RaiseCanExecuteChanged);
            }
        }
    }
}