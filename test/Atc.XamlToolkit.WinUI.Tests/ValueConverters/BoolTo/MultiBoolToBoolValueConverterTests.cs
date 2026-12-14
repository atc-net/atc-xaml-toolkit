// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.WinUI.Tests.ValueConverters;

public sealed class MultiBoolToBoolValueConverterTests
{
    private readonly MultiBoolToBoolValueConverter converter = MultiBoolToBoolValueConverter.Instance;

    private static readonly bool[] AllTrue = [true, true, true];
    private static readonly bool[] OneFalse = [true, false, true];
    private static readonly bool[] AllFalse = [false, false, false];
    private static readonly bool[] Empty = [];

    [Theory]
    [InlineData(true, nameof(AllTrue))]
    [InlineData(false, nameof(OneFalse))]
    [InlineData(true, nameof(Empty))]
    public void Convert_AND_DefaultOperator(
        bool expected,
        string inputSetName)
    {
        // Arrange
        var input = GetInput(inputSetName);

        // Act
        var actual = converter.Convert(input, parameter: null, culture: CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(true, nameof(AllTrue))]
    [InlineData(true, nameof(OneFalse))]
    [InlineData(false, nameof(AllFalse))]
    [InlineData(false, nameof(Empty))]
    public void Convert_OR_WithEnumParameter(
        bool expected,
        string inputSetName)
    {
        // Arrange
        var input = GetInput(inputSetName);

        // Act
        var actual = converter.Convert(
            input,
            parameter: BooleanOperatorType.OR,
            culture: CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Convert_OR_WithStringParameter()
    {
        // Act
        var actual = converter.Convert(
            OneFalse,
            parameter: "or",
            culture: CultureInfo.InvariantCulture);

        // Assert
        Assert.True(actual);
    }

    [Fact]
    public void ConvertBack_Should_Throw_Exception()
    {
        // Act
        var exception = Record.Exception(() => converter.ConvertBack(value: false, parameter: null, culture: null));

        // Assert
        Assert.IsType<NotSupportedException>(exception);
        Assert.Equal("This is a OneWay converter.", exception.Message);
    }

    private static bool[] GetInput(string name) => name switch
    {
        nameof(AllTrue) => AllTrue,
        nameof(OneFalse) => OneFalse,
        nameof(AllFalse) => AllFalse,
        nameof(Empty) => Empty,
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    public void And_TwoValues_IsTrueOnlyWhenBothAre(
        bool expected,
        bool value1,
        bool value2)
        => Assert.Equal(expected, MultiBoolToBoolValueConverter.And(value1, value2));

    [Fact]
    public void And_ThreeAndFourValues_IsTrueOnlyWhenAllAre()
    {
        Assert.True(MultiBoolToBoolValueConverter.And(true, true, true));
        Assert.False(MultiBoolToBoolValueConverter.And(true, true, false));
        Assert.True(MultiBoolToBoolValueConverter.And(true, true, true, true));
        Assert.False(MultiBoolToBoolValueConverter.And(true, true, true, false));
    }

    [Theory]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    [InlineData(false, false, false)]
    public void Or_TwoValues_IsTrueWhenOneIs(
        bool expected,
        bool value1,
        bool value2)
        => Assert.Equal(expected, MultiBoolToBoolValueConverter.Or(value1, value2));

    [Fact]
    public void Or_ThreeAndFourValues_IsTrueWhenOneIs()
    {
        Assert.True(MultiBoolToBoolValueConverter.Or(false, false, true));
        Assert.False(MultiBoolToBoolValueConverter.Or(false, false, false));
        Assert.True(MultiBoolToBoolValueConverter.Or(false, false, false, true));
        Assert.False(MultiBoolToBoolValueConverter.Or(false, false, false, false));
    }
}