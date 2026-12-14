// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.ValueConverters;

[ValueConversion(typeof(bool), typeof(bool))]
public sealed class BoolToInverseBoolValueConverter :
    ValueConverterBase<bool, bool>,
    System.Windows.Data.IValueConverter
{
    public static readonly BoolToInverseBoolValueConverter Instance = new();

    public override bool Convert(
        bool value,
        object? parameter,
        CultureInfo culture)
        => !value;

    public override bool ConvertBack(
        bool value,
        object? parameter,
        CultureInfo culture)
        => !value;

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