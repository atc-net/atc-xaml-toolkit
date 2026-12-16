namespace Atc.XamlToolkit.Data.Converters;

/// <summary>
/// A base class for a value converter with typed input and output.
/// </summary>
/// <typeparam name="TInput">The type of the source value.</typeparam>
/// <typeparam name="TOutput">The type of the target value.</typeparam>
/// <remarks>
/// <para>
/// Through <see cref="IValueConverter"/>, a value of another type, or a <see langword="null"/> the type
/// cannot hold, throws <see cref="UnexpectedTypeException"/>. A <see langword="null"/> is passed on as
/// <see langword="default"/> when the type can hold <see langword="null"/>.
/// </para>
/// <para>
/// <see cref="TryConvert"/> and <see cref="TryConvertBack"/> return <see langword="false"/> for such a value
/// instead. The built-in converters use them to return the platform's unset value, which a binding takes as
/// "no value" and replaces with its <c>FallbackValue</c>.
/// </para>
/// </remarks>
public abstract class ValueConverterBase<TInput, TOutput>
    : IValueConverter
{
    public abstract TOutput Convert(
        TInput value,
        object? parameter,
        CultureInfo culture);

    public abstract TInput ConvertBack(
        TOutput value,
        object? parameter,
        CultureInfo culture);

    object? IValueConverter.Convert(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
    {
        if (!TryCast<TInput>(value, out var typedValue))
        {
            throw new UnexpectedTypeException(value?.GetType() ?? typeof(object), typeof(TInput));
        }

        return Convert(
            typedValue,
            parameter,
            culture);
    }

    object? IValueConverter.ConvertBack(
        object? value,
        Type targetType,
        object? parameter,
        CultureInfo culture)
    {
        if (!TryCast<TOutput>(value, out var typedValue))
        {
            throw new UnexpectedTypeException(value?.GetType() ?? typeof(object), typeof(TOutput));
        }

        return ConvertBack(
            typedValue,
            parameter,
            culture);
    }

    /// <summary>
    /// Converts a value when it is a <typeparamref name="TInput"/>.
    /// </summary>
    /// <param name="value">The value to convert.</param>
    /// <param name="parameter">A user-defined parameter.</param>
    /// <param name="culture">The culture to use.</param>
    /// <param name="result">The converted value, when the method returns <see langword="true"/>.</param>
    /// <returns>
    /// <see langword="true"/> when the value was converted; <see langword="false"/> for a value of another
    /// type, or a <see langword="null"/> that <typeparamref name="TInput"/> cannot hold.
    /// </returns>
    /// <remarks>
    /// An exception thrown by <see cref="Convert(TInput, object?, CultureInfo)"/> is not caught.
    /// </remarks>
    protected bool TryConvert(
        object? value,
        object? parameter,
        CultureInfo culture,
        [MaybeNullWhen(false)] out TOutput result)
    {
        if (!TryCast<TInput>(value, out var typedValue))
        {
            result = default;
            return false;
        }

        result = Convert(
            typedValue,
            parameter,
            culture);
        return true;
    }

    /// <summary>
    /// Converts a value back when it is a <typeparamref name="TOutput"/>.
    /// </summary>
    /// <param name="value">The value to convert back.</param>
    /// <param name="parameter">A user-defined parameter.</param>
    /// <param name="culture">The culture to use.</param>
    /// <param name="result">The converted value, when the method returns <see langword="true"/>.</param>
    /// <returns>
    /// <see langword="true"/> when the value was converted; <see langword="false"/> for a value of another
    /// type, or a <see langword="null"/> that <typeparamref name="TOutput"/> cannot hold.
    /// </returns>
    /// <remarks>
    /// An exception thrown by <see cref="ConvertBack(TOutput, object?, CultureInfo)"/> is not caught.
    /// </remarks>
    protected bool TryConvertBack(
        object? value,
        object? parameter,
        CultureInfo culture,
        [MaybeNullWhen(false)] out TInput result)
    {
        if (!TryCast<TOutput>(value, out var typedValue))
        {
            result = default;
            return false;
        }

        result = ConvertBack(
            typedValue,
            parameter,
            culture);
        return true;
    }

    /// <summary>
    /// A null is taken when the type can hold null: a reference type or a Nullable&lt;T&gt;.
    /// </summary>
    private static bool TryCast<T>(
        object? value,
        [MaybeNullWhen(false)] out T typedValue)
    {
        switch (value)
        {
            case T typed:
                typedValue = typed;
                return true;
            case null when default(T) is null:
                typedValue = default!;
                return true;
            default:
                typedValue = default;
                return false;
        }
    }
}