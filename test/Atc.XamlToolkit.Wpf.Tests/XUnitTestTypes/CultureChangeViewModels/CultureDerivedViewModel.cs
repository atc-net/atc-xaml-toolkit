namespace Atc.XamlToolkit.Wpf.Tests.XUnitTestTypes.CultureChangeViewModels;

public partial class CultureDerivedViewModel(
    ICollection<string> log)
    : CultureBaseViewModel(log)
{
    [NotifyOnCultureChange]
    public string DerivedText => "derived";

    partial void OnCultureChanged()
        => Log.Add("derived.refresh");
}