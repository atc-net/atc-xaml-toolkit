namespace Atc.XamlToolkit.Tests.Data.Converters;

public sealed class ValueConverterBaseTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("true")]
    public void Convert_AValueTheInputTypeCannotTake_ThrowsUnexpectedTypeException(
        object? value)
    {
        // Arrange
        IValueConverter sut = new BoolToTextConverter();

        // Act & Assert
        Assert.Throws<UnexpectedTypeException>(
            () => sut.Convert(value, typeof(string), parameter: null, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("true")]
    public void TryConvert_AValueTheInputTypeCannotTake_ReturnsFalse(
        object? value)
    {
        // Arrange
        var sut = new BoolToTextConverter();

        // Act
        var converted = sut.CallTryConvert(value, out _);

        // Assert
        Assert.False(converted);
    }

    [Fact]
    public void TryConvert_AValueOfTheInputType_ReturnsTheConvertedValue()
    {
        // Arrange
        var sut = new BoolToTextConverter();

        // Act
        var converted = sut.CallTryConvert(true, out var result);

        // Assert
        Assert.True(converted);
        Assert.Equal("yes", result);
    }

    [Fact]
    public void TryConvert_NullForANullableInputType_PassesNullOn()
    {
        // Arrange
        var sut = new NullableBoolToTextConverter();

        // Act
        var converted = sut.CallTryConvert(value: null, out var result);

        // Assert
        Assert.True(converted);
        Assert.Equal("unknown", result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    public void TryConvertBack_AValueTheOutputTypeCannotTake_ReturnsFalse(
        object? value)
    {
        // Arrange
        var sut = new IntToBoolConverter();

        // Act
        var converted = sut.CallTryConvertBack(value, out _);

        // Assert
        Assert.False(converted);
    }

    [Fact]
    public void TryConvertBack_AValueOfTheOutputType_ReturnsTheConvertedValue()
    {
        // Arrange
        var sut = new IntToBoolConverter();

        // Act
        var converted = sut.CallTryConvertBack(true, out var result);

        // Assert
        Assert.True(converted);
        Assert.Equal(1, result);
    }

    [Fact]
    public void TryConvert_TheConverterThrows_LetsTheExceptionThrough()
    {
        // Arrange
        var sut = new IntToBoolConverter();

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => sut.CallTryConvert(-1, out _));
    }

    private sealed class BoolToTextConverter : ValueConverterBase<bool, string>
    {
        public override string Convert(
            bool value,
            object? parameter,
            CultureInfo culture)
            => value ? "yes" : "no";

        public override bool ConvertBack(
            string value,
            object? parameter,
            CultureInfo culture)
            => string.Equals(value, "yes", StringComparison.Ordinal);

        public bool CallTryConvert(
            object? value,
            out string? result)
            => TryConvert(value, parameter: null, CultureInfo.InvariantCulture, out result);
    }

    private sealed class NullableBoolToTextConverter : ValueConverterBase<bool?, string>
    {
        public override string Convert(
            bool? value,
            object? parameter,
            CultureInfo culture)
            => value switch
            {
                true => "yes",
                false => "no",
                null => "unknown",
            };

        public override bool? ConvertBack(
            string value,
            object? parameter,
            CultureInfo culture)
            => throw new NotSupportedException("This is a OneWay converter.");

        public bool CallTryConvert(
            object? value,
            out string? result)
            => TryConvert(value, parameter: null, CultureInfo.InvariantCulture, out result);
    }

    private sealed class IntToBoolConverter : ValueConverterBase<int, bool>
    {
        public override bool Convert(
            int value,
            object? parameter,
            CultureInfo culture)
            => value >= 0
                ? value != 0
                : throw new ArgumentOutOfRangeException(nameof(value), value, "Must not be negative.");

        public override int ConvertBack(
            bool value,
            object? parameter,
            CultureInfo culture)
            => value ? 1 : 0;

        public bool CallTryConvert(
            object? value,
            out bool result)
            => TryConvert(value, parameter: null, CultureInfo.InvariantCulture, out result);

        public bool CallTryConvertBack(
            object? value,
            out int result)
            => TryConvertBack(value, parameter: null, CultureInfo.InvariantCulture, out result);
    }
}