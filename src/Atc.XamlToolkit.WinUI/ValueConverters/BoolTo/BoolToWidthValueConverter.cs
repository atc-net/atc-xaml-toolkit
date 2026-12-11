// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.ValueConverters;

public sealed class BoolToWidthValueConverter :
    ValueConverterBase<bool, double>,
    Microsoft.UI.Xaml.Data.IValueConverter
{
    public static readonly BoolToWidthValueConverter Instance = new();

    public override double Convert(
        bool value,
        object? parameter,
        CultureInfo culture)
    {
        if (!value)
        {
            return 0;
        }

        if (parameter is null ||
            parameter.ToString()?.Equals("Auto", StringComparison.OrdinalIgnoreCase) == true)
        {
            return double.NaN;
        }

        // The parameter is written in XAML, or is a number: it is read with the invariant culture,
        // not the current one, which would turn 12.5 into "12,5" and that into 125.
        var s = System.Convert.ToString(parameter, CultureInfo.InvariantCulture);
        if (s is null)
        {
            return 0;
        }

        return double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var result)
            ? result
            : 0;
    }

    public override bool ConvertBack(
        double value,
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