// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.WinUI.Tests.ValueConverters;

public sealed class NullableIntToStringValueConverterTests
{
    private readonly IValueConverter converter = NullableIntToStringValueConverter.Instance;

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
            converter.Convert(input, targetType: null, parameter: null, language: null));

    [Theory]
    [InlineData(null, null)]
    [InlineData(null, "")]
    [InlineData(null, "   ")]
    [InlineData(123, "123")]
    [InlineData(123, " 123 ")]
    [InlineData(-456, "-456")]
    [InlineData(0, "0")]
    public void ConvertBack(
        int? expected,
        string? input)
        => Assert.Equal(
            expected,
            converter.ConvertBack(input, targetType: null, parameter: null, language: null));

    [Fact]
    public void ConvertBack_Typed_TextThatIsNotAWholeNumber_GivesNull()
        => Assert.Null(NullableIntToStringValueConverter.Instance.ConvertBack("12a", parameter: null, CultureInfo.InvariantCulture));

    /// <summary>
    /// x:Bind casts what ConvertBack returns to the source's type, so there is no value that leaves the source
    /// as it is: text that is not a whole number gives null. Before, the characters other than digits and '-'
    /// were dropped, so "12.5" became 125 and "1e3" became 13.
    /// </summary>
    /// <param name="input">The text to convert back, which is not a whole number.</param>
    [Theory]
    [InlineData("12.5")]
    [InlineData("1e3")]
    [InlineData("12-3")]
    [InlineData("abc")]
    [InlineData("12abc")]
    [InlineData("-")]
    [InlineData("99999999999")]
    public void ConvertBack_TextThatIsNotAWholeNumber_GivesNull(string input)
        => Assert.Null(converter.ConvertBack(input, typeof(int?), parameter: null, language: null));
}