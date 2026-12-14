// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.ValueConverters;

[ValueConversion(typeof(bool), typeof(Visibility))]
public sealed class BoolToVisibilityVisibleValueConverter :
    ValueConverterBase<bool, Visibility>,
    System.Windows.Data.IValueConverter
{
    public static readonly BoolToVisibilityVisibleValueConverter Instance = new();

    public override Visibility Convert(
        bool value,
        object? parameter,
        CultureInfo culture)
        => value
            ? Visibility.Visible
            : Visibility.Collapsed;

    public override bool ConvertBack(
        Visibility value,
        object? parameter,
        CultureInfo culture)
        => value == Visibility.Visible;

    object? System.Windows.Data.IValueConverter.Convert(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
        => TryConvert(value, parameter, culture, out var result)
            ? result
            : DependencyProperty.UnsetValue;

    object? System.Windows.Data.IValueConverter.ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
        => TryConvertBack(value, parameter, culture, out var result)
            ? result
            : DependencyProperty.UnsetValue;
}