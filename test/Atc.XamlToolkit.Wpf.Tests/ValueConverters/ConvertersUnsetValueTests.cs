// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.Wpf.Tests.ValueConverters;

/// <summary>
/// A built-in converter given a value it cannot take (another type, or a <see langword="null"/> its type
/// cannot hold) returns <see cref="DependencyProperty.UnsetValue"/>: the binding then shows its
/// <c>FallbackValue</c>, or leaves the source as it is, instead of throwing.
/// </summary>
public sealed class ConvertersUnsetValueTests
{
    public static TheoryData<IValueConverter, object?> ConvertInputsTheConverterCannotTake
        => new()
        {
            { new BoolToInverseBoolValueConverter(), null },
            { new BoolToInverseBoolValueConverter(), "true" },
            { new BoolToVisibilityCollapsedValueConverter(), null },
            { new BoolToVisibilityCollapsedValueConverter(), 1 },
            { new BoolToVisibilityVisibleValueConverter(), null },
            { new BoolToVisibilityVisibleValueConverter(), 1 },
            { new BoolToWidthValueConverter(), null },
            { new BoolToWidthValueConverter(), "true" },
            { new StringNullOrEmptyToBoolValueConverter(), 1 },
            { new StringNullOrEmptyToInverseBoolValueConverter(), 1 },
            { new StringNullOrEmptyToVisibilityCollapsedValueConverter(), 1 },
            { new StringNullOrEmptyToVisibilityVisibleValueConverter(), 1 },
            { new ToLowerValueConverter(), 1 },
            { new ToUpperValueConverter(), 1 },
        };

    public static TheoryData<IValueConverter, object?> ConvertBackInputsTheConverterCannotTake
        => new()
        {
            { new BoolToInverseBoolValueConverter(), null },
            { new BoolToInverseBoolValueConverter(), "true" },
            { new BoolToVisibilityCollapsedValueConverter(), null },
            { new BoolToVisibilityCollapsedValueConverter(), true },
            { new BoolToVisibilityVisibleValueConverter(), null },
            { new BoolToVisibilityVisibleValueConverter(), true },
            { new NullToVisibilityCollapsedValueConverter(), null },
            { new NullToVisibilityCollapsedValueConverter(), true },
            { new NullToVisibilityVisibleValueConverter(), null },
            { new NullToVisibilityVisibleValueConverter(), true },
        };

    [Theory]
    [MemberData(nameof(ConvertInputsTheConverterCannotTake))]
    public void Convert_AValueTheConverterCannotTake_ReturnsUnsetValue(
        IValueConverter converter,
        object? value)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(converter);

        // Act
        var actual = converter.Convert(value, typeof(object), parameter: null, CultureInfo.InvariantCulture);

        // Assert
        Assert.Same(DependencyProperty.UnsetValue, actual);
    }

    [Theory]
    [MemberData(nameof(ConvertBackInputsTheConverterCannotTake))]
    public void ConvertBack_AValueTheConverterCannotTake_ReturnsUnsetValue(
        IValueConverter converter,
        object? value)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(converter);

        // Act
        var actual = converter.ConvertBack(value, typeof(object), parameter: null, CultureInfo.InvariantCulture);

        // Assert
        Assert.Same(DependencyProperty.UnsetValue, actual);
    }

    [Fact]
    public void OneWayBinding_SourceIsNullForABoolConverter_ShowsTheFallbackValue()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var source = new Source { NullableFlag = null };
            var target = new System.Windows.Controls.Border();

            // Act
            BindingOperations.SetBinding(
                target,
                UIElement.VisibilityProperty,
                new Binding(nameof(Source.NullableFlag))
                {
                    Source = source,
                    Converter = new BoolToVisibilityCollapsedValueConverter(),
                    FallbackValue = Visibility.Hidden,
                });

            // Assert
            Assert.Equal(Visibility.Hidden, target.Visibility);
        });

    [Fact]
    public void TwoWayBinding_TargetValueTheConverterCannotTake_LeavesTheSourceAsItIs()
        => StaThreadRunner.Run(() =>
        {
            // Arrange
            var source = new Source { Flag = true };
            var target = new System.Windows.Controls.CheckBox { IsThreeState = true };
            BindingOperations.SetBinding(
                target,
                System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty,
                new Binding(nameof(Source.Flag))
                {
                    Source = source,
                    Converter = new BoolToInverseBoolValueConverter(),
                    Mode = BindingMode.TwoWay,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                });

            // Act
            target.IsChecked = null;

            // Assert
            Assert.True(source.Flag);
        });

    private sealed class Source
    {
        public bool Flag { get; set; }

        public bool? NullableFlag { get; set; }
    }
}