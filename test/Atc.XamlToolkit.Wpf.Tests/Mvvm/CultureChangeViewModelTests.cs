namespace Atc.XamlToolkit.Wpf.Tests.Mvvm;

[Collection(nameof(CultureChangeGroup))]
public sealed class CultureChangeViewModelTests
{
    [Fact]
    public void NotifyChanged_OnADerivedViewModel_RunsBaseThenDerivedHooks_ThenRaisesBaseThenDerivedProperties()
    {
        // Arrange
        var log = new List<string>();
        var viewModel = new CultureDerivedViewModel(log);
        viewModel.PropertyChanged += (_, e) => log.Add($"raise:{e.PropertyName}");

        // Act
        CultureChange.NotifyChanged();

        // Assert
        log.Should().Equal("base.refresh", "derived.refresh", "raise:BaseTitle", "raise:DerivedText");
    }

    [Fact]
    public void NotifyChanged_WithAParentAndAChild_RunsEveryHookBeforeAnyRaise()
    {
        // Arrange
        var log = new List<string>();
        var parent = new CultureBaseViewModel(log, "parent");
        var child = new CultureBaseViewModel(log, "child");
        parent.PropertyChanged += (_, e) => log.Add($"raise:{e.PropertyName}");
        child.PropertyChanged += (_, e) => log.Add($"raise:{e.PropertyName}");

        // Act
        CultureChange.NotifyChanged();

        // Assert
        log.Should().HaveCount(4);
        log.Take(2).Should().BeEquivalentTo("parent.refresh", "child.refresh");
        log.Skip(2).Should().AllSatisfy(x => x.Should().Be("raise:BaseTitle"));
    }

    [Fact]
    public void NotifyChanged_OnAClassWithOnlyTheClassAttribute_RunsItsHook()
    {
        // Arrange
        var log = new List<string>();
        var viewModel = new CultureStoredTextViewModel(log);
        viewModel.PropertyChanged += (_, e) => log.Add($"raise:{e.PropertyName}");

        // Act
        CultureChange.NotifyChanged();

        // Assert
        log.Should().Equal("stored.refresh", "raise:Message");
        viewModel.Message.Should().Be("refreshed");
    }

    [Fact]
    public void InpcClass_RegistersOnTheFirstSubscriberAndCatchesUp()
    {
        // Arrange
        var log = new List<string>();
        var model = new CultureInpcModel(log);
        CultureChange.NotifyChanged();
        log.Should().BeEmpty();

        // Act
        model.PropertyChanged += (_, e) => log.Add($"raise:{e.PropertyName}");

        // Assert
        log.Should().Equal("inpc.refresh");

        log.Clear();
        CultureChange.NotifyChanged();
        log.Should().Equal("inpc.refresh", "raise:Title");
    }

    [Fact]
    public void InpcClass_WhenItsHookThrowsWhileCatchingUp_KeepsTheSubscriber()
    {
        // Arrange
        var raised = new List<string?>();
        var model = new CultureThrowingInpcModel { ThrowsOnCultureChanged = true };
        CultureChange.NotifyChanged();

        try
        {
            // Act
            var act = () => model.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

            // Assert
            act.Should().Throw<InvalidOperationException>();
        }
        finally
        {
            model.ThrowsOnCultureChanged = false;
        }

        model.Text = "changed";
        raised.Should().Equal("Text");
    }
}