namespace Atc.XamlToolkit.Tests.WeakDelegates;

/// <summary>
/// The four weak delegates follow one set of rules. A null delegate throws ArgumentNullException. An owner,
/// when one is given, decides how long the delegate lives. Without an owner, a delegate whose target the weak
/// delegate holds, a closure or any target with keepTargetAlive, keeps working.
/// The helpers build each delegate in a method of its own, so no local of the test keeps an object alive.
/// </summary>
[SuppressMessage("Major Code Smell", "S1215:\"GC.Collect\" should not be called", Justification = "Required to verify weak-reference behaviour.")]
public sealed class WeakDelegateConsistencyTests
{
    [Fact]
    public void WeakAction_WithANullAction_ThrowsArgumentNullException()
        => Assert.Equal("action", Assert.Throws<ArgumentNullException>(() => new WeakAction(new object(), action: null)).ParamName);

    [Fact]
    public void WeakActionOfT_WithANullAction_ThrowsArgumentNullException()
        => Assert.Equal("action", Assert.Throws<ArgumentNullException>(() => new WeakAction<int>(new object(), action: null)).ParamName);

    [Fact]
    public void WeakFunc_WithANullFunc_ThrowsArgumentNullException()
        => Assert.Equal("func", Assert.Throws<ArgumentNullException>(() => new WeakFunc<int>(new object(), func: null)).ParamName);

    [Fact]
    public void WeakFuncOfT_WithANullFunc_ThrowsArgumentNullException()
        => Assert.Equal("func", Assert.Throws<ArgumentNullException>(() => new WeakFunc<int, int>(new object(), func: null)).ParamName);

    [Fact]
    public void WeakAction_WithoutAnOwner_AndAClosure_Executes()
    {
        // Arrange
        var counter = new Counter();
        var sut = CreateWeakActionWithoutAnOwner(counter);
        ForceFullGarbageCollection();

        // Act
        sut.Execute();

        // Assert
        Assert.True(sut.IsAlive);
        Assert.Equal(1, counter.Value);
    }

    [Fact]
    public void WeakActionOfT_WithoutAnOwner_AndAClosure_Executes()
    {
        // Arrange
        var counter = new Counter();
        var sut = CreateWeakActionOfTWithoutAnOwner(counter);
        ForceFullGarbageCollection();

        // Act
        sut.Execute(3);

        // Assert
        Assert.True(sut.IsAlive);
        Assert.Equal(3, counter.Value);
    }

    [Fact]
    public void WeakFunc_WithoutAnOwner_AndAClosure_ReturnsItsResult()
    {
        // Arrange
        var sut = CreateWeakFuncWithoutAnOwner(limit: 5);
        ForceFullGarbageCollection();

        // Act
        var result = sut.Execute();

        // Assert
        Assert.True(sut.IsAlive);
        Assert.Equal(5, result);
    }

    [Fact]
    public void WeakFuncOfT_WithoutAnOwner_AndAClosure_ReturnsItsResult()
    {
        // Arrange
        var sut = CreateWeakFuncOfTWithoutAnOwner(limit: 5);
        ForceFullGarbageCollection();

        // Act
        var result = sut.Execute(2);

        // Assert
        Assert.True(sut.IsAlive);
        Assert.Equal(7, result);
    }

    [Fact]
    public void WeakAction_WhoseOwnerWasCollected_KeepTargetAlive_IsNotAliveAndDoesNotExecute()
    {
        // Arrange
        var counter = new Counter();
        var (sut, owner) = CreateWeakActionWithAnOwnerThatGoes(counter);
        ForceFullGarbageCollection();

        // Act
        sut.Execute();

        // Assert
        Assert.False(owner.IsAlive);
        Assert.False(sut.IsAlive);
        Assert.Equal(0, counter.Value);
    }

    [Fact]
    public void WeakActionOfT_WhoseOwnerWasCollected_KeepTargetAlive_IsNotAliveAndDoesNotExecute()
    {
        // Arrange
        var counter = new Counter();
        var (sut, owner) = CreateWeakActionOfTWithAnOwnerThatGoes(counter);
        ForceFullGarbageCollection();

        // Act
        sut.Execute(3);

        // Assert
        Assert.False(owner.IsAlive);
        Assert.False(sut.IsAlive);
        Assert.Equal(0, counter.Value);
    }

    [Fact]
    public void WeakFunc_WhoseOwnerWasCollected_KeepTargetAlive_IsNotAliveAndReturnsDefault()
    {
        // Arrange
        var (sut, owner) = CreateWeakFuncWithAnOwnerThatGoes(limit: 5);
        ForceFullGarbageCollection();

        // Act
        var result = sut.Execute();

        // Assert
        Assert.False(owner.IsAlive);
        Assert.False(sut.IsAlive);
        Assert.Equal(0, result);
    }

    [Fact]
    public void WeakFuncOfT_WhoseOwnerWasCollected_KeepTargetAlive_IsNotAliveAndReturnsDefault()
    {
        // Arrange
        var (sut, owner) = CreateWeakFuncOfTWithAnOwnerThatGoes(limit: 5);
        ForceFullGarbageCollection();

        // Act
        var result = sut.Execute(2);

        // Assert
        Assert.False(owner.IsAlive);
        Assert.False(sut.IsAlive);
        Assert.Equal(0, result);
    }

    [Fact]
    public void WeakAction_OfAStaticMethodWhoseOwnerWasCollected_IsNotAliveAndDoesNotExecute()
    {
        // Arrange
        var (sut, owner) = CreateWithAnOwnerThatGoes(o => new WeakAction(o, ThrowWhenExecuted));
        ForceFullGarbageCollection();

        // Act
        var exception = Record.Exception(sut.Execute);

        // Assert
        Assert.False(owner.IsAlive);
        Assert.False(sut.IsAlive);
        Assert.Null(exception);
    }

    [Fact]
    public void WeakActionOfT_OfAStaticMethodWhoseOwnerWasCollected_IsNotAliveAndDoesNotExecute()
    {
        // Arrange
        var (sut, owner) = CreateWithAnOwnerThatGoes(o => new WeakAction<int>(o, ThrowWhenExecuted));
        ForceFullGarbageCollection();

        // Act
        var exception = Record.Exception(() => sut.Execute(3));

        // Assert
        Assert.False(owner.IsAlive);
        Assert.False(sut.IsAlive);
        Assert.Null(exception);
    }

    [Fact]
    public void WeakFunc_OfAStaticMethodWhoseOwnerWasCollected_IsNotAliveAndReturnsDefault()
    {
        // Arrange
        var (sut, owner) = CreateWithAnOwnerThatGoes(o => new WeakFunc<int>(o, Five));
        ForceFullGarbageCollection();

        // Act
        var result = sut.Execute();

        // Assert
        Assert.False(owner.IsAlive);
        Assert.False(sut.IsAlive);
        Assert.Equal(0, result);
    }

    [Fact]
    public void WeakFuncOfT_OfAStaticMethodWhoseOwnerWasCollected_IsNotAliveAndReturnsDefault()
    {
        // Arrange
        var (sut, owner) = CreateWithAnOwnerThatGoes(o => new WeakFunc<int, int>(o, AddOne));
        ForceFullGarbageCollection();

        // Act
        var result = sut.Execute(2);

        // Assert
        Assert.False(owner.IsAlive);
        Assert.False(sut.IsAlive);
        Assert.Equal(0, result);
    }

    [Fact]
    public void WeakFuncOfT_OfAStaticMethodWithAnOwnerThatLives_ReturnsItsResult()
    {
        // Arrange
        var owner = new object();
        var sut = new WeakFunc<int, int>(owner, AddOne);
        ForceFullGarbageCollection();

        // Act
        var result = sut.Execute(2);

        // Assert
        Assert.True(sut.IsAlive);
        Assert.Equal(3, result);
        GC.KeepAlive(owner);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (TSut Sut, WeakReference Owner) CreateWithAnOwnerThatGoes<TSut>(
        Func<object, TSut> create)
    {
        var owner = new object();
        return (create(owner), new WeakReference(owner));
    }

    private static void ThrowWhenExecuted()
        => throw new InvalidOperationException("The static method ran.");

    private static void ThrowWhenExecuted(int value)
        => throw new InvalidOperationException($"The static method ran with {value}.");

    private static int Five()
        => 5;

    private static int AddOne(int value)
        => value + 1;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakAction CreateWeakActionWithoutAnOwner(Counter counter)
        => new(target: null, () => counter.Value++);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakAction<int> CreateWeakActionOfTWithoutAnOwner(
        Counter counter)
        => new(target: null, value => counter.Value += value);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakFunc<int> CreateWeakFuncWithoutAnOwner(int limit)
        => new(target: null, () => limit);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakFunc<int, int> CreateWeakFuncOfTWithoutAnOwner(int limit)
        => new(target: null, value => value + limit);

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakAction Sut, WeakReference Owner) CreateWeakActionWithAnOwnerThatGoes(
        Counter counter)
    {
        var owner = new object();
        return (new WeakAction(owner, () => counter.Value++, keepTargetAlive: true), new WeakReference(owner));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakAction<int> Sut, WeakReference Owner) CreateWeakActionOfTWithAnOwnerThatGoes(
        Counter counter)
    {
        var owner = new object();
        return (new WeakAction<int>(owner, value => counter.Value += value, keepTargetAlive: true), new WeakReference(owner));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakFunc<int> Sut, WeakReference Owner) CreateWeakFuncWithAnOwnerThatGoes(
        int limit)
    {
        var owner = new object();
        return (new WeakFunc<int>(owner, () => limit, keepTargetAlive: true), new WeakReference(owner));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakFunc<int, int> Sut, WeakReference Owner) CreateWeakFuncOfTWithAnOwnerThatGoes(
        int limit)
    {
        var owner = new object();
        return (new WeakFunc<int, int>(owner, value => value + limit, keepTargetAlive: true), new WeakReference(owner));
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
    }
}