// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.ValueConverters;

public sealed class BoolToVisibilityCollapsedValueConverter :
    ValueConverterBase<bool, bool>,
    Avalonia.Data.Converters.IValueConverter
{
    public static readonly BoolToVisibilityCollapsedValueConverter Instance = new();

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

    object? Avalonia.Data.Converters.IValueConverter.Convert(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
        => TryConvert(value, parameter, culture, out var result)
            ? result
            : AvaloniaProperty.UnsetValue;

    object? Avalonia.Data.Converters.IValueConverter.ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
        => TryConvertBack(value, parameter, culture, out var result)
            ? result
            : global::Avalonia.Data.BindingOperations.DoNothing;
}