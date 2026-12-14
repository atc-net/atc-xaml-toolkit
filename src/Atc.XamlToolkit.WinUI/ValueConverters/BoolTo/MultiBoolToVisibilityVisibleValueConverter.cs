// ReSharper disable SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.ValueConverters;

public sealed class MultiBoolToVisibilityVisibleValueConverter :
    MultiValueConverterBase<bool, Visibility>
{
    public static readonly MultiBoolToVisibilityVisibleValueConverter Instance = new();

    /// <summary>
    /// Returns <see cref="Visibility.Visible"/> when both values are <see langword="true"/>, else <see cref="Visibility.Collapsed"/>. For <c>x:Bind</c>,
    /// which calls a function where WinUI has no <c>MultiBinding</c>:
    /// <c>{x:Bind converters:MultiBoolToVisibilityVisibleValueConverter.And(ViewModel.IsValid, ViewModel.IsDirty), Mode=OneWay}</c>.
    /// </summary>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <returns><see cref="Visibility.Visible"/> when all values are <see langword="true"/>.</returns>
    public static Visibility And(
        bool value1,
        bool value2)
        => ToVisibility(value1 && value2);

    /// <inheritdoc cref="And(bool, bool)"/>
    /// <param name="value3">The third value.</param>
    public static Visibility And(
        bool value1,
        bool value2,
        bool value3)
        => ToVisibility(value1 && value2 && value3);

    /// <inheritdoc cref="And(bool, bool, bool)"/>
    /// <param name="value4">The fourth value.</param>
    public static Visibility And(
        bool value1,
        bool value2,
        bool value3,
        bool value4)
        => ToVisibility(value1 && value2 && value3 && value4);

    /// <summary>
    /// Returns <see cref="Visibility.Visible"/> when one of the values is <see langword="true"/>, else <see cref="Visibility.Collapsed"/>. For <c>x:Bind</c>,
    /// which calls a function where WinUI has no <c>MultiBinding</c>:
    /// <c>{x:Bind converters:MultiBoolToVisibilityVisibleValueConverter.Or(ViewModel.HasChanges, ViewModel.IsNew), Mode=OneWay}</c>.
    /// </summary>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <returns><see cref="Visibility.Visible"/> when one of the values is <see langword="true"/>.</returns>
    public static Visibility Or(
        bool value1,
        bool value2)
        => ToVisibility(value1 || value2);

    /// <inheritdoc cref="Or(bool, bool)"/>
    /// <param name="value3">The third value.</param>
    public static Visibility Or(
        bool value1,
        bool value2,
        bool value3)
        => ToVisibility(value1 || value2 || value3);

    /// <inheritdoc cref="Or(bool, bool, bool)"/>
    /// <param name="value4">The fourth value.</param>
    public static Visibility Or(
        bool value1,
        bool value2,
        bool value3,
        bool value4)
        => ToVisibility(value1 || value2 || value3 || value4);

    private static Visibility ToVisibility(bool value)
        => value
            ? Visibility.Visible
            : Visibility.Collapsed;

    public BooleanOperatorType DefaultOperator { get; set; } = BooleanOperatorType.AND;

    public override Visibility Convert(
        bool[] values,
        object? parameter,
        CultureInfo culture)
    {
        var operatorType = BooleanOperatorTypeResolver.Resolve(
            parameter,
            DefaultOperator);

        return operatorType switch
        {
            BooleanOperatorType.AND => values.All(b => b)
                ? Visibility.Visible
                : Visibility.Collapsed,
            BooleanOperatorType.OR => values.Any(b => b)
                ? Visibility.Visible
                : Visibility.Collapsed,
            _ => throw new SwitchCaseDefaultException(nameof(operatorType)),
        };
    }

    public override object?[] ConvertBack(
        Visibility value,
        object? parameter,
        CultureInfo culture)
        => throw new NotSupportedException("This is a OneWay converter.");
}