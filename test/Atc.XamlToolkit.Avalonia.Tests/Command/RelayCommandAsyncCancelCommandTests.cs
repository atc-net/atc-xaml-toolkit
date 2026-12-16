namespace Atc.XamlToolkit.Avalonia.Tests.Command;

/// <summary>
/// The <see cref="IRelayCommandAsync.CancelCommand"/> of the async commands: a <see cref="RelayCommand"/> of the
/// platform that cancels the run and follows <see cref="IRelayCommandAsync.CanBeCanceled"/>.
/// </summary>
/// <remarks>
/// The runs are on a thread of their own, with no dispatcher and no <see cref="SynchronizationContext"/>, so
/// <c>CanExecuteChanged</c> is raised at once and a run ends as soon as its task completes.
/// </remarks>
public sealed class RelayCommandAsyncCancelCommandTests
{
    [Fact]
    public void CancelCommand_IsOneRelayCommandOfThePlatform()
    {
        // Arrange
        using var command = new RelayCommandAsync(_ => Task.CompletedTask);
        using var generic = new RelayCommandAsync<int>((_, _) => Task.CompletedTask);

        // Act
        var cancelCommand = command.CancelCommand;
        var genericCancelCommand = generic.CancelCommand;

        // Assert
        Assert.IsType<RelayCommand>(cancelCommand);
        Assert.Same(cancelCommand, command.CancelCommand);
        Assert.IsType<RelayCommand>(genericCancelCommand);
        Assert.Same(genericCancelCommand, generic.CancelCommand);
    }

    [Fact]
    public void CancelCommand_FollowsARunThatItCancels()
        => RunOnAThreadOfItsOwn(() =>
        {
            // Arrange
            var gate = new TaskCompletionSource();
            var token = CancellationToken.None;
            using var command = new RelayCommandAsync(t =>
            {
                token = t;
                return gate.Task;
            });
            var states = RecordCanExecute(command.CancelCommand);
            var canBeCanceledChanges = CountChanges(command, nameof(IRelayCommandAsync.CanBeCanceled));

            // Act
            var run = command.ExecuteAsync(parameter: null);
            command.CancelCommand.Execute(parameter: null);
            var tokenCancelled = token.IsCancellationRequested;
            gate.SetResult();

            // Assert
            Assert.True(run.IsCompletedSuccessfully);
            Assert.True(tokenCancelled);
            Assert.Equal([true, false, false], states);
            Assert.Equal(3, canBeCanceledChanges());
        });

    [Fact]
    public void CancelCommand_FollowsARunThatItCancels_Generic()
        => RunOnAThreadOfItsOwn(() =>
        {
            // Arrange
            var gate = new TaskCompletionSource();
            var token = CancellationToken.None;
            using var command = new RelayCommandAsync<int>((_, t) =>
            {
                token = t;
                return gate.Task;
            });
            var states = RecordCanExecute(command.CancelCommand);
            var canBeCanceledChanges = CountChanges(command, nameof(IRelayCommandAsync.CanBeCanceled));

            // Act
            var run = command.ExecuteAsync(42);
            command.CancelCommand.Execute(parameter: null);
            var tokenCancelled = token.IsCancellationRequested;
            gate.SetResult();

            // Assert
            Assert.True(run.IsCompletedSuccessfully);
            Assert.True(tokenCancelled);
            Assert.Equal([true, false, false], states);
            Assert.Equal(3, canBeCanceledChanges());
        });

    [Fact]
    public void CancelCommand_OfACommandWithoutAToken_NeverCanExecute()
        => RunOnAThreadOfItsOwn(() =>
        {
            // Arrange
            var gate = new TaskCompletionSource();
            using var command = new RelayCommandAsync(() => gate.Task);
            var states = RecordCanExecute(command.CancelCommand);

            // Act
            var run = command.ExecuteAsync(parameter: null);
            var whileRunning = command.CancelCommand.CanExecute(parameter: null);
            gate.SetResult();

            // Assert
            Assert.True(run.IsCompletedSuccessfully);
            Assert.False(whileRunning);
            Assert.Empty(states);
        });

    private static List<bool> RecordCanExecute(IRelayCommand cancelCommand)
    {
        var states = new List<bool>();
        cancelCommand.CanExecuteChanged += (_, _) => states.Add(cancelCommand.CanExecute(parameter: null));
        return states;
    }

    private static Func<int> CountChanges(
        INotifyPropertyChanged command,
        string propertyName)
    {
        var count = 0;
        command.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == propertyName)
            {
                count++;
            }
        };

        return () => count;
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "The failure is thrown again on the test thread.")]
    private static void RunOnAThreadOfItsOwn(Action action)
    {
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                failure = ExceptionDispatchInfo.Capture(ex);
            }
        });

        thread.Start();
        thread.Join();
        failure?.Throw();
    }
}