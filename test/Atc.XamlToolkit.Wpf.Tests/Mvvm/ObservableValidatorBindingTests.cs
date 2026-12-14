namespace Atc.XamlToolkit.Wpf.Tests.Mvvm;

/// <summary>
/// WPF asks a view model again for a bound property's errors only when <see cref="INotifyDataErrorInfo.ErrorsChanged"/>
/// names that property: an empty name means the object's own errors. These tests bind real elements to an
/// <see cref="ObservableValidator"/> and check that its errors leave the bindings when they go.
/// </summary>
public sealed class ObservableValidatorBindingTests
{
    [Fact]
    public void ClearAllErrors_TakesTheErrorsOffEveryBoundElement()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new PersonViewModel();
            var name = BoundTo(viewModel, nameof(PersonViewModel.Name));
            var age = BoundTo(viewModel, nameof(PersonViewModel.Age));
            viewModel.RunValidateAllProperties();
            System.Windows.Controls.Validation.GetHasError(name).Should().BeTrue();
            System.Windows.Controls.Validation.GetHasError(age).Should().BeTrue();

            // Act
            viewModel.RunClearAllErrors();

            // Assert
            System.Windows.Controls.Validation.GetHasError(name).Should().BeFalse();
            System.Windows.Controls.Validation.GetHasError(age).Should().BeFalse();
        });

    [Fact]
    public void ValidateAllProperties_TakesAnErrorThatWentOffItsBoundElement()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var viewModel = new PersonViewModel();
            var name = BoundTo(viewModel, nameof(PersonViewModel.Name));
            viewModel.RunValidateAllProperties();
            System.Windows.Controls.Validation.GetHasError(name).Should().BeTrue();
            viewModel.SetNameWithoutValidating("Alice");

            // Act
            viewModel.RunValidateAllProperties();

            // Assert
            System.Windows.Controls.Validation.GetHasError(name).Should().BeFalse();
        });

    private static System.Windows.Controls.TextBox BoundTo(
        PersonViewModel viewModel,
        string path)
    {
        var textBox = new System.Windows.Controls.TextBox { DataContext = viewModel };
        textBox.SetBinding(
            System.Windows.Controls.TextBox.TextProperty,
            new Binding(path) { Mode = BindingMode.TwoWay });
        return textBox;
    }

    private sealed class PersonViewModel : ObservableValidator
    {
        private string name = string.Empty;
        private int age;

        public PersonViewModel()
            => InitializeValidation(validateOnPropertyChanged: false);

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Name is required")]
        public string Name
        {
            get => name;
            set
            {
                name = value;
                RaisePropertyChanged();
            }
        }

        [System.ComponentModel.DataAnnotations.Range(18, 120, ErrorMessage = "Age from 18 to 120")]
        public int Age
        {
            get => age;
            set
            {
                age = value;
                RaisePropertyChanged();
            }
        }

        public void SetNameWithoutValidating(string value)
            => Name = value;

        public void RunValidateAllProperties()
            => ValidateAllProperties();

        public void RunClearAllErrors()
            => ClearAllErrors();
    }
}