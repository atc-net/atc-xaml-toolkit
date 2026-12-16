namespace Atc.XamlToolkit.WinUISample.SampleControls.BehaviorsComponents;

/// <summary>
/// Gives the item a selection added, so a command gets the item instead of the
/// <c>SelectionChangedEventArgs</c> of the UI framework.
/// </summary>
public sealed class SelectedItemConverter : Microsoft.UI.Xaml.Data.IValueConverter
{
    public object? Convert(
        object? value,
        Type targetType,
        object? parameter,
        string language)
        => value is Microsoft.UI.Xaml.Controls.SelectionChangedEventArgs { AddedItems.Count: > 0 } args
            ? args.AddedItems[0]
            : null;

    public object? ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        string language)
        => throw new NotSupportedException();
}