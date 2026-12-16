// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.Avalonia.Tests.ValueConverters;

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
    /// Text that is not a whole number is a binding error, so the binding leaves the source as it is and shows
    /// the error. Before, the characters other than digits and '-' were dropped, so "12.5" became 125.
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
    public void ConvertBack_TextThatIsNotAWholeNumber_IsABindingError(
        string input)
    {
        // Act
        var result = converter.ConvertBack(input, typeof(int?), parameter: null, culture: null);

        // Assert
        var notification = Assert.IsType<global::Avalonia.Data.BindingNotification>(result);
        Assert.Equal(global::Avalonia.Data.BindingErrorType.Error, notification.ErrorType);
        var error = Assert.IsType<FormatException>(notification.Error);
        Assert.Contains(input, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TwoWayTextBoxBinding_TextThatIsNotAWholeNumber_KeepsTheTextAndTheSourceValue()
        => RunWithBoundTextBox((textBox, source) =>
        {
            // Arrange
            Type(textBox, "12");

            // Act
            Type(textBox, "12a");

            // Assert
            Assert.Equal("12a", textBox.Text);
            Assert.Equal(12, source.Value);
            Assert.True(global::Avalonia.Controls.DataValidationErrors.GetHasErrors(textBox));
        });

    [Fact]
    public void TwoWayTextBoxBinding_MinusSignTypedFirst_LetsANegativeNumberBeTyped()
        => RunWithBoundTextBox((textBox, source) =>
        {
            // Arrange
            Type(textBox, "12");

            // Act
            Type(textBox, "-");
            var textAfterMinus = textBox.Text;
            Type(textBox, "-5");

            // Assert
            Assert.Equal("-", textAfterMinus);
            Assert.Equal(-5, source.Value);
            Assert.False(global::Avalonia.Controls.DataValidationErrors.GetHasErrors(textBox));
        });

    [Fact]
    public void TwoWayTextBoxBinding_EmptyText_SetsTheSourceToNull()
        => RunWithBoundTextBox((textBox, source) =>
        {
            // Arrange
            Type(textBox, "12");

            // Act
            Type(textBox, string.Empty);

            // Assert
            Assert.Null(source.Value);
            Assert.False(global::Avalonia.Controls.DataValidationErrors.GetHasErrors(textBox));
        });

    /// <summary>
    /// Shows a TextBox bound two-way, updating on every change, to a nullable int through the converter.
    /// </summary>
    private static void RunWithBoundTextBox(
        Action<global::Avalonia.Controls.TextBox, NullableIntSource> test)
        => HeadlessRunner.Run(() =>
        {
            var source = new NullableIntSource();
            var textBox = new global::Avalonia.Controls.TextBox();
            var window = HeadlessRunner.ShowInWindow(textBox);

            try
            {
                textBox.Bind(
                    global::Avalonia.Controls.TextBox.TextProperty,
                    new global::Avalonia.Data.Binding(nameof(NullableIntSource.Value))
                    {
                        Source = source,
                        Mode = global::Avalonia.Data.BindingMode.TwoWay,
                        UpdateSourceTrigger = global::Avalonia.Data.UpdateSourceTrigger.PropertyChanged,
                        Converter = NullableIntToStringValueConverter.Instance,
                    });

                test(textBox, source);
            }
            finally
            {
                window.Close();
            }
        });

    private static void Type(
        global::Avalonia.Controls.TextBox textBox,
        string text)
    {
        textBox.Text = text;
        HeadlessRunner.PumpDispatcher();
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