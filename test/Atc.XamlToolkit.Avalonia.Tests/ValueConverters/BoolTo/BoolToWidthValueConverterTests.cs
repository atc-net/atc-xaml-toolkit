// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.Avalonia.Tests.ValueConverters;

public sealed class BoolToWidthValueConverterTests
{
    private readonly IValueConverter converter = BoolToWidthValueConverter.Instance;

    [Theory]
    [InlineData(0, false, null)]
    [InlineData(double.NaN, true, null)]
    [InlineData(10, true, 10)]
    [InlineData(double.NaN, true, "Auto")]
    public void Convert(
        double expected,
        bool input,
        object? parameter)
        => Assert.Equal(
            expected,
            converter.Convert(input, targetType: null!, parameter, culture: null!));

    [Theory]
    [InlineData(10.5, "10.5", "en-US")]
    [InlineData(10.5, "10.5", "da-DK")]
    [InlineData(10.5, 10.5, "en-US")]
    [InlineData(10.5, 10.5, "da-DK")]
    [InlineData(12.5, 12.5, "de-DE")]
    public void Convert_IsIndependentOfCurrentCulture(
        double expected,
        object parameter,
        string cultureName)
    {
        // Arrange
        var originalCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);

        try
        {
            // Act
            var actual = converter.Convert(value: true, targetType: null!, parameter, culture: null!);

            // Assert
            Assert.Equal(expected, actual);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    /// <summary>
    /// Only a plain number is read here; units such as 1in are WPF only.
    /// </summary>
    /// <param name="parameter">The converter parameter, text that is not a plain number.</param>
    [Theory]
    [InlineData("abc")]
    [InlineData("1in")]
    [InlineData("10 px")]
    public void Convert_ParameterThatIsNotANumber_ReturnsZero(string parameter)
        => Assert.Equal(
            0d,
            converter.Convert(value: true, targetType: null!, parameter, culture: null!));

    [Fact]
    public void ConvertBack_Should_Throw_Exception()
    {
        // Act
        var exception = Record.Exception(() => converter.ConvertBack(value: null, targetType: null!, parameter: null, culture: null!));

        // Assert
        Assert.IsType<NotSupportedException>(exception);
        Assert.Equal("This is a OneWay converter.", exception.Message);
    }
}