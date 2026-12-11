namespace Atc.XamlToolkit.Wpf.Tests.XUnitTestTypes.CultureChangeViewModels;

public partial class CultureBaseViewModel : ViewModelBase
{
    private readonly string name;

    [ObservableProperty]
    [NotifyOnCultureChange]
    private string baseTitle = string.Empty;

    public CultureBaseViewModel(
        ICollection<string> log,
        string name = "base")
    {
        Log = log;
        this.name = name;
    }

    protected ICollection<string> Log { get; }

    partial void OnCultureChanged()
        => Log.Add($"{name}.refresh");
}