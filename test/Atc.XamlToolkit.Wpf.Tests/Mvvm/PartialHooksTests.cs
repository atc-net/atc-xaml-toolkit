namespace Atc.XamlToolkit.Wpf.Tests.Mvvm;

/// <summary>
/// The partial hooks of <c>[ObservableProperty(GeneratePartialHooks = true)]</c> get the new value, or the old and the
/// new value: the Changing hooks while the property still has the old value, the Changed hooks once it has the new one.
/// </summary>
public sealed class PartialHooksTests
{
    [Fact]
    public void Set_CallsTheHooksWithTheOldAndTheNewValue_BeforeAndAfterThePropertyChanges()
    {
        // Arrange
        var sut = new PartialHooksViewModel();

        // Act
        sut.Name = "Grace";
        sut.Name = "Linus";

        // Assert
        sut.Calls.Should().Equal(
            "Changing(Grace) Name=Ada",
            "Changing(Ada, Grace) Name=Ada",
            "Changed(Grace) Name=Grace",
            "Changed(Ada, Grace) Name=Grace",
            "Changing(Linus) Name=Grace",
            "Changing(Grace, Linus) Name=Grace",
            "Changed(Linus) Name=Linus",
            "Changed(Grace, Linus) Name=Linus");
    }

    [Fact]
    public void Set_ToTheSameValue_CallsNoHook()
    {
        // Arrange
        var sut = new PartialHooksViewModel();

        // Act
        sut.Name = "Ada";

        // Assert
        sut.Calls.Should().BeEmpty();
    }
}