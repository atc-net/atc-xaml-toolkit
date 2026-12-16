namespace Atc.XamlToolkit.WpfSample.SampleControls.BehaviorsComponents;

/// <summary>
/// Gives the item a selection added, so a command gets the item instead of the
/// <c>SelectionChangedEventArgs</c> of the UI framework.
/// </summary>
public sealed class SelectedItemConverter : System.Windows.Data.IValueConverter
{
    public object? Convert(
        object? value,
        Type targetType,
        object? parameter,
        System.Globalization.CultureInfo culture)
        => value is System.Windows.Controls.SelectionChangedEventArgs { AddedItems.Count: > 0 } args
            ? args.AddedItems[0]
            : null;

    public object? ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        System.Globalization.CultureInfo culture)
        => throw new NotSupportedException();
}