// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.ValueConverters;

/// <summary>
/// The former name of <see cref="NullableIntToStringValueConverter"/>, which converts the same way:
/// from a nullable integer to its text, and back.
/// </summary>
[SuppressMessage("Info Code Smell", "S1133:Deprecated code should be removed", Justification = "Kept until the next major version, so existing XAML keeps working.")]
[Obsolete("Use NullableIntToStringValueConverter: the conversion goes from int? to string, as that name says. This name will be removed in a future major version.")]
public sealed class StringToNullableIntValueConverter :
    ValueConverterBase<int?, string>,
    Microsoft.UI.Xaml.Data.IValueConverter
{
    public static readonly StringToNullableIntValueConverter Instance = new();

    private static readonly Microsoft.UI.Xaml.Data.IValueConverter Converter = NullableIntToStringValueConverter.Instance;

    public override string Convert(
        int? value,
        object? parameter,
        CultureInfo culture)
        => NullableIntToStringValueConverter.Instance.Convert(value, parameter, culture);

    public override int? ConvertBack(
        string value,
        object? parameter,
        CultureInfo culture)
        => NullableIntToStringValueConverter.Instance.ConvertBack(value, parameter, culture);

    object? Microsoft.UI.Xaml.Data.IValueConverter.Convert(
        object? value,
        Type targetType,
        object? parameter,
        string language)
        => Converter.Convert(value, targetType, parameter, language);

    object? Microsoft.UI.Xaml.Data.IValueConverter.ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        string language)
        => Converter.ConvertBack(value, targetType, parameter, language);
}