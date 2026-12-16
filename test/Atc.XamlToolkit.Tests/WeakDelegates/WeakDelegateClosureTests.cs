namespace Atc.XamlToolkit.Tests.WeakDelegates;

/// <summary>
/// A lambda that captures a local gets a compiler-generated closure object as its target, and
/// nothing but the delegate holds that object. The helpers build each delegate in a method of its
/// own, so no local of the test keeps the closure alive when the garbage collector runs.
/// </summary>
[SuppressMessage("Major Code Smell", "S1215:\"GC.Collect\" should not be called", Justification = "Required to verify weak-reference behaviour.")]
public sealed class WeakDelegateClosureTests
{
    [Fact]
    public void WeakAction_WithAClosure_StillExecutes_AfterAGarbageCollection()
    {
        // Arrange
        var counter = new Counter();
        var sut = CreateWeakAction(counter, increment: 2);
        ForceFullGarbageCollection();

        // Act
        sut.Execute();

        // Assert
        Assert.True(sut.IsAlive);
        Assert.Equal(2, counter.Value);
    }

    [Fact]
    public void WeakActionOfT_WithAClosure_StillExecutes_AfterAGarbageCollection()
    {
        // Arrange
        var counter = new Counter();
        var sut = CreateWeakActionOfT(counter, increment: 2);
        ForceFullGarbageCollection();

        // Act
        sut.Execute(3);

        // Assert
        Assert.True(sut.IsAlive);
        Assert.Equal(5, counter.Value);
    }

    [Fact]
    public void WeakFunc_WithAClosure_StillReturnsItsResult_AfterAGarbageCollection()
    {
        // Arrange
        var sut = CreateWeakFunc(limit: 3);
        ForceFullGarbageCollection();

        // Act
        var result = sut.Execute();

        // Assert
        Assert.True(sut.IsAlive);
        Assert.True(result);
    }

    [Fact]
    public void WeakFuncOfT_WithAClosure_StillReturnsItsResult_AfterAGarbageCollection()
    {
        // Arrange
        var sut = CreateWeakFuncOfT(limit: 3);
        ForceFullGarbageCollection();

        // Act
        var result = sut.Execute(2);

        // Assert
        Assert.True(sut.IsAlive);
        Assert.True(result);
    }

    [Fact]
    public void WeakAction_WithAMethodOfAnotherObject_LetsThatObjectGo()
    {
        // Arrange
        var (sut, owner) = CreateWeakActionOnAMethodOfItsOwner();

        // Act
        ForceFullGarbageCollection();

        // Assert
        Assert.False(owner.IsAlive);
        Assert.False(sut.IsAlive);
    }

    [Fact]
    public void WeakActionOfT_WithAClosureAndAnOwner_StillExecutes_WhileTheOwnerLives()
    {
        // Arrange
        var owner = new object();
        var counter = new Counter();
        var sut = CreateWeakActionOfTWithAnOwner(owner, counter, increment: 2);
        ForceFullGarbageCollection();

        // Act
        sut.Execute(3);

        // Assert
        Assert.True(sut.IsAlive);
        Assert.Equal(5, counter.Value);
        GC.KeepAlive(owner);
    }

    [Fact]
    public void WeakActionOfT_WithAClosureThatCapturesItsOwner_LetsTheOwnerGo()
    {
        // Arrange
        var (sut, owner) = CreateWeakActionOfTWithAClosureThatCapturesItsOwner();

        // Act
        ForceFullGarbageCollection();

        // Assert
        Assert.False(owner.IsAlive);
        Assert.False(sut.IsAlive);
    }

    [Fact]
    public void WeakActionOfT_WithAClosureAndAnOwner_LetsTheClosureGo_AfterMarkForDeletion()
    {
        // Arrange
        var owner = new object();
        var (sut, closure) = CreateWeakActionOfTWithAnOwnerAndGetItsClosure(owner);

        // Act
        sut.MarkForDeletion();
        ForceFullGarbageCollection();

        // Assert
        Assert.False(closure.IsAlive);
        GC.KeepAlive(owner);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakAction CreateWeakAction(
        Counter counter,
        int increment)
        => new(() => counter.Value += increment);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakAction<int> CreateWeakActionOfT(
        Counter counter,
        int increment)
        => new(value => counter.Value += value + increment);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakFunc<bool> CreateWeakFunc(int limit)
        => new(() => limit > 0);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakFunc<int, bool> CreateWeakFuncOfT(int limit)
        => new(value => value < limit);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakAction Sut, WeakReference Owner) CreateWeakActionOnAMethodOfItsOwner()
    {
        var owner = new Counter();
        return (new WeakAction(owner.Increment), new WeakReference(owner));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakAction<int> CreateWeakActionOfTWithAnOwner(
        object owner,
        Counter counter,
        int increment)
        => new(owner, value => counter.Value += value + increment);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakAction<int> Sut, WeakReference Owner) CreateWeakActionOfTWithAClosureThatCapturesItsOwner()
    {
        var owner = new Counter();
        var increment = 2;
        var sut = new WeakAction<int>(owner, value => owner.Value += value + increment);
        return (sut, new WeakReference(owner));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakAction<int> Sut, WeakReference Closure) CreateWeakActionOfTWithAnOwnerAndGetItsClosure(
        object owner)
    {
        var counter = new Counter();
        Action<int> action = value => counter.Value += value;
        return (new WeakAction<int>(owner, action), new WeakReference(action.Target));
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
    }
}