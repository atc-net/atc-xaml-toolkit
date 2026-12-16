// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.Wpf.Tests.ValueConverters;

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
            converter.Convert(input, targetType: null, parameter: null, culture: null));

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
            converter.ConvertBack(input, targetType: null, parameter: null, culture: null));

    [Fact]
    public void ConvertBack_Typed_TextThatIsNotAWholeNumber_GivesNull()
        => Assert.Null(NullableIntToStringValueConverter.Instance.ConvertBack("12a", parameter: null, CultureInfo.InvariantCulture));

    /// <summary>
    /// Text that is not a whole number is a conversion error, as in a binding to an int? without a converter.
    /// Before, the characters other than digits and '-' were dropped, so "12.5" became 125 and "1e3" became 13.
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
    public void ConvertBack_TextThatIsNotAWholeNumber_IsAConversionError(
        string input)
        => Assert.Same(
            DependencyProperty.UnsetValue,
            converter.ConvertBack(input, typeof(int?), parameter: null, culture: null));

    [Fact]
    public void TwoWayTextBoxBinding_TextThatIsNotAWholeNumber_KeepsTheTextAndTheSourceValue()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var source = new NullableIntSource();
            var textBox = CreateBoundTextBox(source);
            Type(textBox, "12");

            // Act
            Type(textBox, "12a");

            // Assert
            Assert.Equal("12a", textBox.Text);
            Assert.Equal(12, source.Value);
            Assert.True(System.Windows.Controls.Validation.GetHasError(textBox));
        });

    [Fact]
    public void TwoWayTextBoxBinding_MinusSignTypedFirst_LetsANegativeNumberBeTyped()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var source = new NullableIntSource();
            var textBox = CreateBoundTextBox(source);
            Type(textBox, "12");

            // Act
            Type(textBox, "-");
            var textAfterMinus = textBox.Text;
            Type(textBox, "-5");

            // Assert
            Assert.Equal("-", textAfterMinus);
            Assert.Equal(-5, source.Value);
            Assert.False(System.Windows.Controls.Validation.GetHasError(textBox));
        });

    [Fact]
    public void TwoWayTextBoxBinding_EmptyText_SetsTheSourceToNull()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var source = new NullableIntSource();
            var textBox = CreateBoundTextBox(source);
            Type(textBox, "12");

            // Act
            Type(textBox, string.Empty);

            // Assert
            Assert.Null(source.Value);
            Assert.False(System.Windows.Controls.Validation.GetHasError(textBox));
        });

    private static System.Windows.Controls.TextBox CreateBoundTextBox(
        NullableIntSource source)
    {
        var textBox = new System.Windows.Controls.TextBox();
        textBox.SetBinding(
            System.Windows.Controls.TextBox.TextProperty,
            new Binding(nameof(NullableIntSource.Value))
            {
                Source = source,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                Converter = NullableIntToStringValueConverter.Instance,
            });
        return textBox;
    }

    private static void Type(
        System.Windows.Controls.TextBox textBox,
        string text)
    {
        textBox.Text = text;
        StaThreadRunner.PumpDispatcher();
    }

    private sealed class NullableIntSource : System.ComponentModel.INotifyPropertyChanged
    {
        private int? value;

        public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

        public int? Value
        {
            get => value;
            set
            {
                this.value = value;
                PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Value)));
            }
        }
    }
}