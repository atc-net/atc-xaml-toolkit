namespace Atc.XamlToolkit.Tests.Threading;

public sealed class UiDispatcherPriorityTests
{
    [Fact]
    public void Default_IsNormal()
        => Assert.Equal(UiDispatcherPriority.Normal, default);

    [Fact]
    public void Values_AreOrderedFromLowToHigh()
    {
        Assert.True(UiDispatcherPriority.Low < UiDispatcherPriority.Normal);
        Assert.True(UiDispatcherPriority.Normal < UiDispatcherPriority.High);
    }
}