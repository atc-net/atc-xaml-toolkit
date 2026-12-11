namespace Atc.XamlToolkit.Wpf.Tests.XUnitTestTypes.CultureChangeViewModels;

[INotifyPropertyChanged]
[NotifyOnCultureChange]
public partial class CultureThrowingInpcModel
{
    [ObservableProperty]
    private string text = string.Empty;

    public bool ThrowsOnCultureChanged { get; set; }

    partial void OnCultureChanged()
    {
        if (ThrowsOnCultureChanged)
        {
            throw new InvalidOperationException("The hook throws.");
        }
    }
}