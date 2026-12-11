namespace Atc.XamlToolkit.AvaloniaSample.SourceGeneratorTesting.ShadowedNames;

/// <summary>
/// A plain class with generated property change notification, in a namespace with types named
/// like the ones its generated code uses.
/// </summary>
[INotifyPropertyChanged]
[NotifyOnCultureChange]
public sealed partial class ShadowedNamesItem
{
    [ObservableProperty]
    private int count;
}