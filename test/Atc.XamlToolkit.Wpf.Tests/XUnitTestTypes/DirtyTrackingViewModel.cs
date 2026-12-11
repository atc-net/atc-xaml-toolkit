namespace Atc.XamlToolkit.Wpf.Tests.XUnitTestTypes;

public sealed partial class DirtyTrackingViewModel : ViewModelBase
{
    [ObservableProperty(UseIsDirty = true)]
    [NotifyPropertyChangedFor(nameof(Title))]
    private string name = string.Empty;

    public string Title => IsDirty ? Name + " *" : Name;
}