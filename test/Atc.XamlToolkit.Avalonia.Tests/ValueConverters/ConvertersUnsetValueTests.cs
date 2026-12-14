// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.Avalonia.Tests.ValueConverters;

/// <summary>
/// A built-in converter given a value it cannot take (another type, or a <see langword="null"/> its type
/// cannot hold) does not fail the binding. <c>Convert</c> returns
/// <see cref="global::Avalonia.AvaloniaProperty.UnsetValue"/>, so the binding shows its <c>FallbackValue</c>;
/// <c>ConvertBack</c> returns <see cref="global::Avalonia.Data.BindingOperations.DoNothing"/>, so the source is
/// left as it is (for the unset value, Avalonia sets the source to its type's default).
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
            { new BoolToVisibilityCollapsedValueConverter(), "true" },
            { new BoolToVisibilityVisibleValueConverter(), null },
            { new BoolToVisibilityVisibleValueConverter(), "true" },
            { new NullToVisibilityCollapsedValueConverter(), null },
            { new NullToVisibilityCollapsedValueConverter(), "true" },
            { new NullToVisibilityVisibleValueConverter(), null },
            { new NullToVisibilityVisibleValueConverter(), "true" },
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
        Assert.Same(global::Avalonia.AvaloniaProperty.UnsetValue, actual);
    }

    [Theory]
    [MemberData(nameof(ConvertBackInputsTheConverterCannotTake))]
    public void ConvertBack_AValueTheConverterCannotTake_ReturnsDoNothing(
        IValueConverter converter,
        object? value)
    {
        // Arrange
        ArgumentNullException.ThrowIfNull(converter);

        // Act
        var actual = converter.ConvertBack(value, typeof(object), parameter: null, CultureInfo.InvariantCulture);

        // Assert
        Assert.Same(global::Avalonia.Data.BindingOperations.DoNothing, actual);
    }

    [Fact]
    public void OneWayBinding_SourceIsNullForABoolConverter_ShowsTheFallbackValue()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var source = new Source { NullableFlag = null };
            var target = new global::Avalonia.Controls.Border();

            // Act
            target.Bind(
                global::Avalonia.Visual.IsVisibleProperty,
                new global::Avalonia.Data.Binding(nameof(Source.NullableFlag))
                {
                    Source = source,
                    Converter = new BoolToVisibilityCollapsedValueConverter(),
                    FallbackValue = false,
                });
            HeadlessRunner.PumpDispatcher();

            // Assert
            Assert.False(target.IsVisible);
        });

    [Fact]
    public void TwoWayBinding_TargetValueTheConverterCannotTake_LeavesTheSourceAsItIs()
        => HeadlessRunner.Run(() =>
        {
            // Arrange
            var source = new Source { Flag = true };
            var target = new global::Avalonia.Controls.CheckBox { IsThreeState = true };
            var window = HeadlessRunner.ShowInWindow(target);

            try
            {
                target.Bind(
                    global::Avalonia.Controls.Primitives.ToggleButton.IsCheckedProperty,
                    new global::Avalonia.Data.Binding(nameof(Source.Flag))
                    {
                        Source = source,
                        Converter = new BoolToInverseBoolValueConverter(),
                        Mode = global::Avalonia.Data.BindingMode.TwoWay,
                    });
                HeadlessRunner.PumpDispatcher();

                // Act
                target.IsChecked = null;
                HeadlessRunner.PumpDispatcher();

                // Assert
                Assert.True(source.Flag);
            }
            finally
            {
                window.Close();
            }
        });

    private sealed class Source
    {
        public bool Flag { get; set; }

        public bool? NullableFlag { get; set; }
    }
}