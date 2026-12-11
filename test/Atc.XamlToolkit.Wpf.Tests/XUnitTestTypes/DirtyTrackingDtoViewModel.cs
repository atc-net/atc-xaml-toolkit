namespace Atc.XamlToolkit.Wpf.Tests.XUnitTestTypes;

[ObservableDtoViewModel(typeof(DirtyTrackingDto), UseIsDirty = true)]
public sealed partial class DirtyTrackingDtoViewModel : ViewModelBase
{
}