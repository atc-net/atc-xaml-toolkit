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
/// In a binding, text that is not a whole number, such as "12.5" or "-", is a conversion error, as in a
/// binding to an <see langword="int"/>? without a converter: the binding leaves the source as it is, the
/// text stays as typed and the error is shown.
/// The typed <see cref="ConvertBack(string, object?, CultureInfo)"/> gives <see langword="null"/> for such text.
/// </remarks>
[ValueConversion(typeof(int?), typeof(string))]
public sealed class NullableIntToStringValueConverter :
    ValueConverterBase<int?, string>,
    System.Windows.Data.IValueConverter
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

    object? System.Windows.Data.IValueConverter.Convert(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
        => value switch
        {
            null => Convert(null, parameter, culture),
            int intValue => Convert(intValue, parameter, culture),
            _ => null,
        };

    object? System.Windows.Data.IValueConverter.ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
    {
        if (value is not string text || string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        // A conversion error, so the binding leaves the source as it is and the text stays as typed.
        return ConvertBack(text, parameter, culture) is { } number
            ? number
            : DependencyProperty.UnsetValue;
    }
}