namespace Atc.XamlToolkit.Wpf.Tests.XUnitTestTypes.CultureChangeViewModels;

[INotifyPropertyChanged]
public partial class CultureInpcModel(
    ICollection<string> log)
{
    [NotifyOnCultureChange]
    public string Title => "inpc";

    partial void OnCultureChanged()
        => log.Add("inpc.refresh");
}