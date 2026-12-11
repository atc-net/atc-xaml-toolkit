namespace Atc.XamlToolkit.Wpf.Tests.XUnitTestTypes.CultureChangeViewModels;

[NotifyOnCultureChange]
public sealed partial class CultureStoredTextViewModel(
    ICollection<string> log)
    : ViewModelBase
{
    [ObservableProperty]
    private string message = string.Empty;

    partial void OnCultureChanged()
    {
        log.Add("stored.refresh");
        Message = "refreshed";
    }
}