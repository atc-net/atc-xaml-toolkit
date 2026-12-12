// ReSharper disable once CheckNamespace
namespace Atc.XamlToolkit.ValueConverters;

/// <summary>
/// Converts a nullable integer to its text, and text back to a nullable integer.
/// <see langword="null"/> is shown as an empty string; text that is empty, white space or not a
/// whole number converts back to <see langword="null"/>.
/// </summary>
/// <remarks>
/// The text is read with <see cref="NumberStyles.Integer"/> in the culture of the binding: white space
/// around the number is allowed, a decimal point, an exponent and other characters are not.
/// In a binding, text that is not a whole number, such as "12.5" or "-", is a binding error: the binding
/// leaves the source as it is, the text stays as typed and the error is shown.
/// The typed <see cref="ConvertBack(string, object?, CultureInfo)"/> gives <see langword="null"/> for such text.
/// </remarks>
public sealed class NullableIntToStringValueConverter :
    ValueConverterBase<int?, string>,
    Avalonia.Data.Converters.IValueConverter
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

    object? Avalonia.Data.Converters.IValueConverter.Convert(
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

    object? Avalonia.Data.Converters.IValueConverter.ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
    {
        if (value is not string text || string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        // A binding error, so the binding leaves the source as it is and the text stays as typed.
        return ConvertBack(text, parameter, culture) is { } number
            ? number
            : new Avalonia.Data.BindingNotification(
                new FormatException($"'{text}' is not a whole number."),
                Avalonia.Data.BindingErrorType.Error);
    }
}