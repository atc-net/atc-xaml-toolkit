namespace Atc.XamlToolkit.Wpf.Tests.XUnitTestTypes;

[NotifyDataErrorInfo]
public sealed partial class SignUpViewModel : ViewModelBase
{
    [ObservableProperty]
    [System.ComponentModel.DataAnnotations.Required]
    private string email = string.Empty;

    [ObservableProperty]
    private string notes = string.Empty;

    public void AddNotesError(string error)
        => AddError(nameof(Notes), error);
}