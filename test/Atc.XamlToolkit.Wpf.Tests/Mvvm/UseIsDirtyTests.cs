namespace Atc.XamlToolkit.Wpf.Tests.Mvvm;

/// <summary>
/// A listener of a generated property's PropertyChanged, such as the CanExecute of a command
/// refreshed by [NotifyCanExecuteChangedFor], must see IsDirty already set.
/// </summary>
public sealed class UseIsDirtyTests
{
    [Fact]
    public void ObservableProperty_SetsIsDirty_BeforeItRaisesPropertyChanged()
    {
        // Arrange
        var sut = new DirtyTrackingViewModel();
        var seen = new List<string>();
        sut.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(DirtyTrackingViewModel.Name) or nameof(DirtyTrackingViewModel.Title))
            {
                seen.Add($"{e.PropertyName}:{sut.IsDirty}:{sut.Title}");
            }
        };

        // Act
        sut.Name = "Ada";

        // Assert
        seen.Should().Equal("Name:True:Ada *", "Title:True:Ada *");
    }

    [Fact]
    public void ObservableDtoViewModel_SetsIsDirty_BeforeItRaisesPropertyChanged()
    {
        // Arrange
        var sut = new DirtyTrackingDtoViewModel(new DirtyTrackingDto());
        var isDirtyWhenNameChanged = false;
        sut.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(DirtyTrackingDto.Name))
            {
                isDirtyWhenNameChanged = sut.IsDirty;
            }
        };

        // Act
        sut.Name = "Ada";

        // Assert
        isDirtyWhenNameChanged.Should().BeTrue();
    }
}