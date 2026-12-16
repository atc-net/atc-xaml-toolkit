namespace Atc.XamlToolkit.Tests.WeakDelegates;

/// <summary>
/// An instance delegate is called through a delegate made once per method, not through reflection: no argument
/// array, no boxing. The method shapes a delegate can have keep working, and a method the invoker cannot call is
/// still called through reflection.
/// </summary>
public sealed class WeakDelegateInvokerTests
{
    private const int Calls = 1000;

    [Fact]
    public void WeakActionOfT_OfAnInstanceMethod_AllocatesNothingPerCall()
    {
        // Arrange
        var counter = new Counter();
        var sut = new WeakAction<int>(counter.Add, keepTargetAlive: true);
        sut.Execute(1);

        // Act
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var i = 0; i < Calls; i++)
        {
            sut.Execute(1);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // Assert
        Assert.Equal(0, allocated);
        Assert.Equal(Calls + 1, counter.Count);
    }

    [Fact]
    public void WeakFuncOfT_OfAnInstanceMethod_AllocatesNothingPerCall()
    {
        // Arrange
        var counter = new Counter();
        var sut = new WeakFunc<int, bool>(counter.IsPositive, keepTargetAlive: true);
        _ = sut.Execute(1);

        // Act
        var before = GC.GetAllocatedBytesForCurrentThread();
        var results = 0;

        for (var i = 0; i < Calls; i++)
        {
            if (sut.Execute(1))
            {
                results++;
            }
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // Assert
        Assert.Equal(0, allocated);
        Assert.Equal(Calls, results);
    }

    [Fact]
    public void WeakAction_And_WeakFunc_OfAnInstanceMethod_Call_It()
    {
        // Arrange
        var counter = new Counter();
        var action = new WeakAction(counter.Increment, keepTargetAlive: true);
        var func = new WeakFunc<int>(counter.Next, keepTargetAlive: true);

        // Act
        action.Execute();
        var result = func.Execute();

        // Assert
        Assert.Equal(2, result);
        Assert.Equal(2, counter.Count);
    }

    /// <summary>
    /// A method that takes object can be an Action&lt;string&gt;: the parameter is contravariant.
    /// </summary>
    [Fact]
    public void WeakActionOfT_WithAMethodThatTakesABaseType_PassesTheArgument()
    {
        // Arrange
        var recorder = new Recorder();
        Action<string> action = recorder.Record;
        var sut = new WeakAction<string>(action, keepTargetAlive: true);

        // Act
        sut.Execute("a");
        sut.Execute("b");

        // Assert
        Assert.Equal(["a", "b"], recorder.Values);
    }

    /// <summary>
    /// A method that returns string can be a Func&lt;object&gt;: the return value is covariant.
    /// </summary>
    [Fact]
    public void WeakFunc_WithAMethodThatReturnsADerivedType_ReturnsIt()
    {
        // Arrange
        var recorder = new Recorder();
        Func<object> func = recorder.Describe;
        var sut = new WeakFunc<object>(func, keepTargetAlive: true);

        // Act
        var result = sut.Execute();

        // Assert
        Assert.Equal("recorder", result);
    }

    [Fact]
    public void WeakAction_OfAVirtualMethod_CallsTheOverride()
    {
        // Arrange
        Animal animal = new Dog();
        var sut = new WeakFunc<string>(animal.Sound, keepTargetAlive: true);

        // Act & Assert
        Assert.Equal("woof", sut.Execute());
        Assert.Equal("woof", sut.Execute());
    }

    [Fact]
    public void WeakAction_OfAMethodDeclaredOnABaseClass_CallsItOnTheDerivedTarget()
    {
        // Arrange
        var dog = new Dog();
        var sut = new WeakFunc<string>(dog.Name, keepTargetAlive: true);

        // Act & Assert
        Assert.Equal("Dog", sut.Execute());
    }

    /// <summary>
    /// A method of a struct has a boxed copy as its target; it is called through reflection, as before.
    /// </summary>
    [Fact]
    public void WeakFunc_OfAMethodOfAStruct_IsStillCalled()
    {
        // Arrange
        var point = new Point(3, 4);
        var sut = new WeakFunc<int>(point.Sum, keepTargetAlive: true);

        // Act & Assert
        Assert.Equal(7, sut.Execute());
        Assert.Equal(7, sut.Execute());
    }

    [Fact]
    public void WeakActionOfT_OfTheSameMethod_OnTwoTargets_CallsEachOnItsOwnTarget()
    {
        // Arrange - the invoker is shared per method; the target is not
        var first = new Counter();
        var second = new Counter();
        var firstAction = new WeakAction<int>(first.Add, keepTargetAlive: true);
        var secondAction = new WeakAction<int>(second.Add, keepTargetAlive: true);

        // Act
        firstAction.Execute(1);
        secondAction.Execute(5);

        // Assert
        Assert.Equal(1, first.Count);
        Assert.Equal(5, second.Count);
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Auto)]
    private readonly record struct Point(
        int X,
        int Y)
    {
        public int Sum()
            => X + Y;
    }

    private sealed class Counter
    {
        public int Count { get; private set; }

        public void Increment()
            => Count++;

        public void Add(int value)
            => Count += value;

        public int Next()
            => ++Count;

        public bool IsPositive(int value)
        {
            Count++;
            return value > 0;
        }
    }

    private sealed class Recorder
    {
        public string Name { get; init; } = "recorder";

        public List<object> Values { get; } = [];

        public void Record(object value)
            => Values.Add(value);

        public string Describe()
            => Name;
    }

    private class Animal
    {
        public virtual string Sound()
            => "...";

        public string Name()
            => GetType().Name;
    }

    private sealed class Dog : Animal
    {
        public override string Sound()
            => "woof";
    }
}