// ReSharper disable SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.ValueConverters;

public sealed class MultiBoolToBoolValueConverter :
    MultiValueConverterBase<bool, bool>
{
    public static readonly MultiBoolToBoolValueConverter Instance = new();

    /// <summary>
    /// Returns <see langword="true"/> when both values are <see langword="true"/>. For <c>x:Bind</c>,
    /// which calls a function where WinUI has no <c>MultiBinding</c>:
    /// <c>{x:Bind converters:MultiBoolToBoolValueConverter.And(ViewModel.IsValid, ViewModel.IsDirty), Mode=OneWay}</c>.
    /// </summary>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <returns><see langword="true"/> when all values are <see langword="true"/>.</returns>
    public static bool And(
        bool value1,
        bool value2)
        => value1 && value2;

    /// <inheritdoc cref="And(bool, bool)"/>
    /// <param name="value3">The third value.</param>
    public static bool And(
        bool value1,
        bool value2,
        bool value3)
        => value1 && value2 && value3;

    /// <inheritdoc cref="And(bool, bool, bool)"/>
    /// <param name="value4">The fourth value.</param>
    public static bool And(
        bool value1,
        bool value2,
        bool value3,
        bool value4)
        => value1 && value2 && value3 && value4;

    /// <summary>
    /// Returns <see langword="true"/> when one of the values is <see langword="true"/>. For <c>x:Bind</c>,
    /// which calls a function where WinUI has no <c>MultiBinding</c>:
    /// <c>{x:Bind converters:MultiBoolToBoolValueConverter.Or(ViewModel.HasChanges, ViewModel.IsNew), Mode=OneWay}</c>.
    /// </summary>
    /// <param name="value1">The first value.</param>
    /// <param name="value2">The second value.</param>
    /// <returns><see langword="true"/> when one of the values is <see langword="true"/>.</returns>
    public static bool Or(
        bool value1,
        bool value2)
        => value1 || value2;

    /// <inheritdoc cref="Or(bool, bool)"/>
    /// <param name="value3">The third value.</param>
    public static bool Or(
        bool value1,
        bool value2,
        bool value3)
        => value1 || value2 || value3;

    /// <inheritdoc cref="Or(bool, bool, bool)"/>
    /// <param name="value4">The fourth value.</param>
    public static bool Or(
        bool value1,
        bool value2,
        bool value3,
        bool value4)
        => value1 || value2 || value3 || value4;

    public BooleanOperatorType DefaultOperator { get; set; } = BooleanOperatorType.AND;

    public override bool Convert(
        bool[] values,
        object? parameter,
        CultureInfo culture)
    {
        var operatorType = BooleanOperatorTypeResolver.Resolve(
            parameter,
            DefaultOperator);

        return operatorType switch
        {
            BooleanOperatorType.AND => values.All(b => b),
            BooleanOperatorType.OR => values.Any(b => b),
            _ => throw new SwitchCaseDefaultException(nameof(operatorType)),
        };
    }

    public override object[] ConvertBack(
        bool value,
        object? parameter,
        CultureInfo culture)
        => throw new NotSupportedException("This is a OneWay converter.");
}