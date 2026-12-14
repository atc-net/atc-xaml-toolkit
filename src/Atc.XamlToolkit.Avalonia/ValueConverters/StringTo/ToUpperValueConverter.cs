// ReSharper disable once CheckNamespace
namespace Atc.XamlToolkit.ValueConverters;

public sealed class ToUpperValueConverter :
    ValueConverterBase<string, string>,
    Avalonia.Data.Converters.IValueConverter
{
    public static readonly ToUpperValueConverter Instance = new();

    public override string Convert(
        string value,
        object? parameter,
        CultureInfo culture)
        => string.IsNullOrEmpty(value)
            ? value
            : value.ToUpper(culture);

    public override string ConvertBack(
        string value,
        object? parameter,
        CultureInfo culture)
        => throw new NotSupportedException("This is a OneWay converter.");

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
        => ((IValueConverter)this).ConvertBack(
            value,
            targetType,
            parameter,
            culture);
}