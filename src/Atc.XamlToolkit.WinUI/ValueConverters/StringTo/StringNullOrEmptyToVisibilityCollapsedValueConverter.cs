// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.ValueConverters;

public sealed class StringNullOrEmptyToVisibilityCollapsedValueConverter :
    ValueConverterBase<string?, Visibility>,
    Microsoft.UI.Xaml.Data.IValueConverter
{
    public static readonly StringNullOrEmptyToVisibilityCollapsedValueConverter Instance = new();

    public override Visibility Convert(
        string? value,
        object? parameter,
        CultureInfo culture)
        => value is null || string.IsNullOrEmpty(value)
            ? Visibility.Collapsed
            : Visibility.Visible;

    public override string? ConvertBack(
        Visibility value,
        object? parameter,
        CultureInfo culture)
        => throw new NotSupportedException("This is a OneWay converter.");

    object? Microsoft.UI.Xaml.Data.IValueConverter.Convert(
        object? value,
        Type targetType,
        object? parameter,
        string language)
        => ((IValueConverter)this).Convert(
            value,
            targetType,
            parameter,
            ConverterLanguage.ToCulture(language));

    object? Microsoft.UI.Xaml.Data.IValueConverter.ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        string language)
        => ((IValueConverter)this).ConvertBack(
            value,
            targetType,
            parameter,
            ConverterLanguage.ToCulture(language));
}