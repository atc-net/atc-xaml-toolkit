// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.Avalonia.Tests.ValueConverters;

// The obsolete name keeps working, and converts as NullableIntToStringValueConverter does.
#pragma warning disable CS0618
public sealed class StringToNullableIntValueConverterTests
{
    private readonly IValueConverter converter = StringToNullableIntValueConverter.Instance;

    [Theory]
    [InlineData("", null)]
    [InlineData("123", 123)]
    [InlineData("-456", -456)]
    [InlineData("0", 0)]
    public void Convert(
        string expected,
        int? input)
        => Assert.Equal(
            expected,
            converter.Convert(input, targetType: null, parameter: null, culture: null));

    [Theory]
    [InlineData(null, null)]
    [InlineData(null, "   ")]
    [InlineData(123, "123")]
    [InlineData(-456, "-456")]
    [InlineData(0, "0")]
    public void ConvertBack(
        int? expected,
        string? input)
        => Assert.Equal(
            expected,
            converter.ConvertBack(input, targetType: null, parameter: null, culture: null));

    [Theory]
    [InlineData("12.5")]
    [InlineData("1e3")]
    public void ConvertBack_TextThatIsNotAWholeNumber_IsABindingError(
        string input)
        => Assert.IsType<global::Avalonia.Data.BindingNotification>(
            converter.ConvertBack(input, typeof(int?), parameter: null, culture: null));
}
#pragma warning restore CS0618