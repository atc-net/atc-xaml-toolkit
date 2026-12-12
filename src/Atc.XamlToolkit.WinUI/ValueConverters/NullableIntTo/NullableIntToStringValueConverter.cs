// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.ValueConverters;

/// <summary>
/// Converts a nullable integer to its text, and text back to a nullable integer.
/// <see langword="null"/> is shown as an empty string; text that is empty, white space or not a
/// whole number converts back to <see langword="null"/>.
/// </summary>
/// <remarks>
/// The text is read with <see cref="NumberStyles.Integer"/> in the culture of the binding: white space
/// around the number is allowed, a decimal point, an exponent and other characters are not.
/// In a binding, text that is not a whole number, such as "12.5" or "-", gives <see langword="null"/>:
/// x:Bind casts the result to the source's type, so there is no value that leaves the source as it is.
/// The typed <see cref="ConvertBack(string, object?, CultureInfo)"/> gives <see langword="null"/> for such text.
/// </remarks>
public sealed class NullableIntToStringValueConverter :
    ValueConverterBase<int?, string>,
    Microsoft.UI.Xaml.Data.IValueConverter
{
    public static readonly NullableIntToStringValueConverter Instance = new();

    public override string Convert(
        int? value,
        object? parameter,
        CultureInfo culture)
        => value is null
            ? string.Empty
            : value.Value.ToString(culture);

    public override int? ConvertBack(
        string value,
        object? parameter,
        CultureInfo culture)
        => int.TryParse(value, NumberStyles.Integer, culture, out var result)
            ? result
            : null;

    object? Microsoft.UI.Xaml.Data.IValueConverter.Convert(
        object? value,
        Type targetType,
        object? parameter,
        string language)
        => value switch
        {
            null => Convert(null, parameter, ConverterLanguage.ToCulture(language)),
            int intValue => Convert(intValue, parameter, ConverterLanguage.ToCulture(language)),
            _ => null,
        };

    object? Microsoft.UI.Xaml.Data.IValueConverter.ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        string language)
        => value is string text
            ? ConvertBack(text, parameter, ConverterLanguage.ToCulture(language))
            : null;
}