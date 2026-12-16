namespace Atc.XamlToolkit.Wpf.Tests.Command;

/// <summary>
/// A command built from a lambda that captures a local must keep working for as long as the
/// command lives. The helpers build each command in a method of its own, so no local of the test
/// keeps the lambda's closure alive when the garbage collector runs.
/// </summary>
[SuppressMessage("Major Code Smell", "S1215:\"GC.Collect\" should not be called", Justification = "Required to verify weak-reference behaviour.")]
public sealed class RelayCommandClosureTests
{
    [Fact]
    public void RelayCommand_WithAClosure_StillCanExecuteAndExecutes_AfterAGarbageCollection()
    {
        // Arrange
        var counter = new Counter();
        var sut = CreateRelayCommand(counter, limit: 3);
        ForceFullGarbageCollection();

        // Act
        var canExecute = sut.CanExecute(parameter: null);
        sut.Execute(parameter: null);

        // Assert
        Assert.True(canExecute);
        Assert.Equal(3, counter.Value);
    }

    [Fact]
    public void RelayCommandOfT_WithAClosure_StillCanExecuteAndExecutes_AfterAGarbageCollection()
    {
        // Arrange
        var counter = new Counter();
        var sut = CreateRelayCommandOfT(counter, limit: 3);
        ForceFullGarbageCollection();

        // Act
        var canExecute = sut.CanExecute(2);
        sut.Execute(2);

        // Assert
        Assert.True(canExecute);
        Assert.Equal(5, counter.Value);
    }

    [Fact]
    public void RelayCommandAsync_WithAClosure_StillCanExecute_AfterAGarbageCollection()
    {
        // Arrange
        using var sut = CreateRelayCommandAsync(limit: 3);
        ForceFullGarbageCollection();

        // Act
        var canExecute = sut.CanExecute(parameter: null);

        // Assert
        Assert.True(canExecute);
    }

    [Fact]
    public void RelayCommand_WithAMethodOfItsOwner_LetsTheOwnerGo()
    {
        // Arrange
        var (sut, owner) = CreateRelayCommandOnAMethodOfItsOwner();

        // Act
        ForceFullGarbageCollection();

        // Assert
        Assert.False(owner.IsAlive);
        Assert.False(sut.CanExecute(parameter: null));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static RelayCommand CreateRelayCommand(
        Counter counter,
        int limit)
        => new(() => counter.Value += limit, () => limit > 0);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static RelayCommand<int> CreateRelayCommandOfT(
        Counter counter,
        int limit)
        => new(value => counter.Value += value + limit, value => value < limit);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static RelayCommandAsync CreateRelayCommandAsync(int limit)
        => new(() => Task.CompletedTask, () => limit > 0);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (RelayCommand Sut, WeakReference Owner) CreateRelayCommandOnAMethodOfItsOwner()
    {
        var owner = new Counter();
        return (new RelayCommand(owner.Increment, owner.CanIncrement), new WeakReference(owner));
    }

    private static void ForceFullGarbageCollection()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    private sealed class Counter
    {
        public int Value { get; set; }

        public void Increment()
            => Value++;

        public bool CanIncrement()
            => Value >= 0;
    }
}