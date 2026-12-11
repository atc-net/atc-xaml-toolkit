namespace Atc.XamlToolkit.Tests.WeakDelegates;

public sealed class WeakActionExecuteWithObjectTests
{
    [Fact]
    public void ExecuteWithObject_Null_ForAReferenceType_PassesNull()
    {
        var received = new List<string?>();
        var sut = new WeakAction<string?>(x => received.Add(x), keepTargetAlive: true);

        sut.ExecuteWithObject(parameter: null);

        Assert.Equal([null], received);
    }

    [Fact]
    public void ExecuteWithObject_Null_ForANullableValueType_PassesNull()
    {
        var received = new List<int?>();
        var sut = new WeakAction<int?>(x => received.Add(x), keepTargetAlive: true);

        sut.ExecuteWithObject(parameter: null);

        Assert.Equal([null], received);
    }

    [Fact]
    public void ExecuteWithObject_Null_ForAValueType_Throws()
    {
        var received = new List<int>();
        var sut = new WeakAction<int>(x => received.Add(x), keepTargetAlive: true);

        Assert.Throws<ArgumentNullException>(() => sut.ExecuteWithObject(parameter: null));
        Assert.Empty(received);
    }

    [Fact]
    public void ExecuteWithObject_Value_IsPassed()
    {
        var received = new List<string?>();
        var sut = new WeakAction<string?>(x => received.Add(x), keepTargetAlive: true);

        sut.ExecuteWithObject("text");

        Assert.Equal(["text"], received);
    }
}