namespace Atc.XamlToolkit.WinUI.Tests.XUnitTestTypes;

/// <summary>
/// A converter that records what it is called with, and gives the text "converted".
/// </summary>
internal sealed partial class RecordingEventArgsConverter : Microsoft.UI.Xaml.Data.IValueConverter
{
    public List<(object? Value, Type TargetType, object? Parameter, string Language)> Calls { get; } = [];

    public object Convert(
        object? value,
        Type targetType,
        object? parameter,
        string language)
    {
        Calls.Add((value, targetType, parameter, language));
        return "converted";
    }

    public object ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        string language)
        => throw new NotSupportedException();
}