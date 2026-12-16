// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.WinUI.Tests.ValueConverters;

/// <summary>
/// A built-in converter given a value it cannot take (another type, or a null its type cannot hold)
/// returns DependencyProperty.UnsetValue: a {Binding} then shows its FallbackValue, or leaves the source
/// as it is, instead of throwing. An x:Bind casts the result to the target type, so there it still fails.
/// </summary>
/// <param name="ui">The UI thread with XAML that the converters run on and the test windows open on.</param>
[Collection(nameof(XamlWindowGroup))]
public sealed class ConvertersUnsetValueTests(XamlUiThread ui)
{
    public static TheoryData<string, object?> ConvertInputsTheConverterCannotTake
        => new()
        {
            { nameof(BoolToInverseBoolValueConverter), null },
            { nameof(BoolToInverseBoolValueConverter), "true" },
            { nameof(BoolToVisibilityCollapsedValueConverter), null },
            { nameof(BoolToVisibilityCollapsedValueConverter), 1 },
            { nameof(BoolToVisibilityVisibleValueConverter), null },
            { nameof(BoolToVisibilityVisibleValueConverter), 1 },
            { nameof(BoolToWidthValueConverter), null },
            { nameof(BoolToWidthValueConverter), "true" },
            { nameof(StringNullOrEmptyToBoolValueConverter), 1 },
            { nameof(StringNullOrEmptyToInverseBoolValueConverter), 1 },
            { nameof(StringNullOrEmptyToVisibilityCollapsedValueConverter), 1 },
            { nameof(StringNullOrEmptyToVisibilityVisibleValueConverter), 1 },
            { nameof(ToLowerValueConverter), 1 },
            { nameof(ToUpperValueConverter), 1 },
        };

    public static TheoryData<string, object?> ConvertBackInputsTheConverterCannotTake
        => new()
        {
            { nameof(BoolToInverseBoolValueConverter), null },
            { nameof(BoolToInverseBoolValueConverter), "true" },
            { nameof(BoolToVisibilityCollapsedValueConverter), null },
            { nameof(BoolToVisibilityCollapsedValueConverter), true },
            { nameof(BoolToVisibilityVisibleValueConverter), null },
            { nameof(BoolToVisibilityVisibleValueConverter), true },
            { nameof(NullToVisibilityCollapsedValueConverter), null },
            { nameof(NullToVisibilityCollapsedValueConverter), true },
            { nameof(NullToVisibilityVisibleValueConverter), null },
            { nameof(NullToVisibilityVisibleValueConverter), true },
        };

    [Theory]
    [MemberData(nameof(ConvertInputsTheConverterCannotTake))]
    public void Convert_AValueTheConverterCannotTake_ReturnsUnsetValue(
        string converterName,
        object? value)
    {
        // Arrange
        var converter = Create(converterName);

        // Act
        var actual = ui.Run(() => converter.Convert(value, typeof(object), parameter: null, language: string.Empty));

        // Assert
        Assert.True(ui.Run(() => ReferenceEquals(DependencyProperty.UnsetValue, actual)));
    }

    [Theory]
    [MemberData(nameof(ConvertBackInputsTheConverterCannotTake))]
    public void ConvertBack_AValueTheConverterCannotTake_ReturnsUnsetValue(
        string converterName,
        object? value)
    {
        // Arrange
        var converter = Create(converterName);

        // Act
        var actual = ui.Run(() => converter.ConvertBack(value, typeof(object), parameter: null, language: string.Empty));

        // Assert
        Assert.True(ui.Run(() => ReferenceEquals(DependencyProperty.UnsetValue, actual)));
    }

    [Fact]
    public async Task OneWayBinding_SourceIsNullForABoolConverter_ShowsTheFallbackValue()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var source = new ConverterBindingSource { NullableFlag = null };
        var target = host.Run(() => new Border());
        await host.ShowAsync(target);

        // Act
        host.Run(() => target.SetBinding(
            UIElement.VisibilityProperty,
            new Microsoft.UI.Xaml.Data.Binding
            {
                Path = new PropertyPath(nameof(ConverterBindingSource.NullableFlag)),
                Source = source,
                Converter = new BoolToVisibilityVisibleValueConverter(),
                FallbackValue = Visibility.Collapsed,
            }));
        await host.WaitForQueuedWorkAsync();

        // Assert
        Assert.Equal(Visibility.Collapsed, host.Run(() => target.Visibility));
    }

    [Fact]
    public async Task TwoWayBinding_TargetValueTheConverterCannotTake_LeavesTheSourceAsItIs()
    {
        // Arrange
        using var host = new XamlWindowHost(ui);
        var source = new ConverterBindingSource { Flag = true };
        var target = host.Run(() => new CheckBox { IsThreeState = true });
        await host.ShowAsync(target);
        host.Run(() => target.SetBinding(
            Microsoft.UI.Xaml.Controls.Primitives.ToggleButton.IsCheckedProperty,
            new Microsoft.UI.Xaml.Data.Binding
            {
                Path = new PropertyPath(nameof(ConverterBindingSource.Flag)),
                Source = source,
                Converter = new BoolToInverseBoolValueConverter(),
                Mode = Microsoft.UI.Xaml.Data.BindingMode.TwoWay,
            }));
        await host.WaitForQueuedWorkAsync();

        // Act
        host.Run(() => target.IsChecked = null);
        await host.WaitForQueuedWorkAsync();

        // Assert
        Assert.True(source.Flag);
    }

    private static Microsoft.UI.Xaml.Data.IValueConverter Create(
        string converterName)
        => converterName switch
        {
            nameof(BoolToInverseBoolValueConverter) => new BoolToInverseBoolValueConverter(),
            nameof(BoolToVisibilityCollapsedValueConverter) => new BoolToVisibilityCollapsedValueConverter(),
            nameof(BoolToVisibilityVisibleValueConverter) => new BoolToVisibilityVisibleValueConverter(),
            nameof(BoolToWidthValueConverter) => new BoolToWidthValueConverter(),
            nameof(NullToVisibilityCollapsedValueConverter) => new NullToVisibilityCollapsedValueConverter(),
            nameof(NullToVisibilityVisibleValueConverter) => new NullToVisibilityVisibleValueConverter(),
            nameof(StringNullOrEmptyToBoolValueConverter) => new StringNullOrEmptyToBoolValueConverter(),
            nameof(StringNullOrEmptyToInverseBoolValueConverter) => new StringNullOrEmptyToInverseBoolValueConverter(),
            nameof(StringNullOrEmptyToVisibilityCollapsedValueConverter) => new StringNullOrEmptyToVisibilityCollapsedValueConverter(),
            nameof(StringNullOrEmptyToVisibilityVisibleValueConverter) => new StringNullOrEmptyToVisibilityVisibleValueConverter(),
            nameof(ToLowerValueConverter) => new ToLowerValueConverter(),
            nameof(ToUpperValueConverter) => new ToUpperValueConverter(),
            _ => throw new ArgumentOutOfRangeException(nameof(converterName), converterName, message: null),
        };
}