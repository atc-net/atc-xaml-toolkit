namespace Atc.XamlToolkit.Avalonia.Tests.XUnitTestTypes;

/// <summary>
/// A converter that records what it is called with, and gives the text "converted".
/// </summary>
internal sealed class RecordingEventArgsConverter : global::Avalonia.Data.Converters.IValueConverter
{
    public List<(object? Value, Type TargetType, object? Parameter, System.Globalization.CultureInfo Culture)> Calls { get; } = [];

    public object? Convert(
        object? value,
        Type targetType,
        object? parameter,
        System.Globalization.CultureInfo culture)
    {
        Calls.Add((value, targetType, parameter, culture));
        return "converted";
    }

    public object? ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        System.Globalization.CultureInfo culture)
        => throw new NotSupportedException();
}