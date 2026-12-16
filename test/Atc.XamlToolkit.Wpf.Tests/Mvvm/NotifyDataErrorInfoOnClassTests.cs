namespace Atc.XamlToolkit.Wpf.Tests.Mvvm;

/// <summary>
/// <c>[NotifyDataErrorInfo]</c> on a class validates, in the setter, the members with a validation attribute, before
/// <c>PropertyChanged</c> is raised, and leaves the errors of the other members to the code that sets them.
/// </summary>
public sealed class NotifyDataErrorInfoOnClassTests
{
    [Fact]
    public void Set_OfAMemberWithAValidationAttribute_ValidatesBeforePropertyChangedIsRaised()
    {
        // Arrange
        var sut = new SignUpViewModel
        {
            Email = "ada@example.com",
        };

        var hasErrorsWhenEmailChanged = new List<bool>();
        sut.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SignUpViewModel.Email))
            {
                hasErrorsWhenEmailChanged.Add(sut.HasErrors);
            }
        };

        // Act
        sut.Email = string.Empty;
        sut.Email = "grace@example.com";

        // Assert
        hasErrorsWhenEmailChanged.Should().Equal(true, false);
        sut.GetErrors(nameof(SignUpViewModel.Email)).Cast<object>().Should().BeEmpty();
    }

    [Fact]
    public void Set_OfAMemberWithoutAValidationAttribute_KeepsTheErrorsCodeSet()
    {
        // Arrange
        var sut = new SignUpViewModel();
        sut.AddNotesError("Notes are checked by the server.");

        // Act
        sut.Notes = "Changed";

        // Assert
        sut.GetErrors(nameof(SignUpViewModel.Notes)).Cast<object>().Should().Equal("Notes are checked by the server.");
        sut.HasErrors.Should().BeTrue();
    }
}