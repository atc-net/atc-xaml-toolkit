namespace Atc.XamlToolkit.Command;

/// <summary>
/// Converts a raw command parameter (as delivered by a XAML <c>CommandParameter</c>)
/// to the parameter type of a generic command.
/// </summary>
internal static class CommandParameterConverter
{
    private static readonly ConcurrentDictionary<Type, TypeConverter?> TextConverters = new();

    /// <summary>
    /// Converts <paramref name="parameter"/> to <typeparamref name="T"/> when it is an
    /// <see cref="IConvertible"/> of another type; otherwise returns it unchanged.
    /// Text is read with the invariant culture, as XAML literals are culture-invariant.
    /// Enum and <see cref="Nullable{T}"/> parameter types are supported, and text for a type that is
    /// not <see cref="IConvertible"/> (<see cref="Guid"/>, <see cref="TimeSpan"/>, <see cref="Uri"/>,
    /// <see cref="DateTimeOffset"/>, a type with a <see cref="TypeConverterAttribute"/>) is read by the
    /// type's <see cref="TypeConverter"/>.
    /// </summary>
    /// <typeparam name="T">The command parameter type.</typeparam>
    /// <param name="parameter">The raw command parameter.</param>
    /// <returns>The converted parameter.</returns>
    /// <exception cref="InvalidCastException">The conversion is not supported.</exception>
    /// <exception cref="FormatException">The parameter is not in a format recognized by <typeparamref name="T"/>.</exception>
    /// <exception cref="OverflowException">The parameter is out of the range of <typeparamref name="T"/>.</exception>
    public static object? Convert<T>(object? parameter)
    {
        if (parameter is null or T)
        {
            return parameter;
        }

        var targetType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);

        // A XAML CommandParameter is text. A type Convert.ChangeType cannot make from text is read
        // by its type converter, with the invariant culture, as XAML reads it.
        if (parameter is string text &&
            GetTextConverter(targetType) is { } textConverter)
        {
            return ConvertFromText(textConverter, text, targetType);
        }

        if (parameter is not IConvertible)
        {
            return parameter;
        }

        return targetType.IsEnum
            ? ConvertToEnum(targetType, parameter)
            : System.Convert.ChangeType(parameter, targetType, CultureInfo.InvariantCulture);
    }

    private static object ConvertToEnum(
        Type enumType,
        object parameter)
    {
        object value;

        if (parameter is string text)
        {
            if (!Enum.TryParse(enumType, text, ignoreCase: false, out var parsed))
            {
                throw new FormatException($"'{text}' is not a value of {enumType.Name}.");
            }

            value = parsed!;
        }
        else if (parameter is bool or char)
        {
            // Enum.ToObject accepts these, but they are not numbers a caller means as an enum.
            throw new InvalidCastException($"Cannot convert {parameter.GetType().Name} to {enumType.Name}.");
        }
        else
        {
            try
            {
                value = Enum.ToObject(enumType, parameter);
            }
            catch (ArgumentException ex)
            {
                throw new InvalidCastException($"Cannot convert {parameter.GetType().Name} to {enumType.Name}.", ex);
            }
        }

        // Enum.TryParse and Enum.ToObject take any number, also one the enum does not define.
        return IsValueOf(enumType, value)
            ? value
            : throw new FormatException($"'{parameter}' is not a value of {enumType.Name}.");
    }

    /// <summary>
    /// A defined value, or for a [Flags] enum a combination of defined values. A combination
    /// is written as names ("Read, Write"); an undefined number is written as digits.
    /// </summary>
    private static bool IsValueOf(
        Type enumType,
        object value)
    {
        if (Enum.IsDefined(enumType, value))
        {
            return true;
        }

        if (!enumType.IsDefined(typeof(FlagsAttribute), inherit: false))
        {
            return false;
        }

        var text = value.ToString()!;
        return text.Length > 0 && !char.IsDigit(text[0]) && text[0] != '-';
    }

    /// <summary>
    /// The type converter of a type that is neither an enum nor IConvertible, when it reads text.
    /// </summary>
    private static TypeConverter? GetTextConverter(Type targetType)
    {
        if (targetType.IsEnum ||
            typeof(IConvertible).IsAssignableFrom(targetType))
        {
            return null;
        }

        return TextConverters.GetOrAdd(targetType, CreateTextConverter);
    }

    private static TypeConverter? CreateTextConverter(Type targetType)
    {
        var converter = TypeDescriptor.GetConverter(targetType);
        return converter.CanConvertFrom(typeof(string))
            ? converter
            : null;
    }

    private static object? ConvertFromText(
        TypeConverter converter,
        string text,
        Type targetType)
    {
        try
        {
            return converter.ConvertFromInvariantString(text);
        }
        catch (Exception ex) when (ex is not FormatException)
        {
            // Type converters differ in what they throw: ArgumentException, NotSupportedException, ...
            throw new FormatException($"'{text}' is not a {targetType.Name}.", ex);
        }
    }

    /// <summary>
    /// Converts <paramref name="parameter"/> like <see cref="Convert{T}"/>, but reports a
    /// failed conversion through the return value instead of an exception.
    /// </summary>
    /// <typeparam name="T">The command parameter type.</typeparam>
    /// <param name="parameter">The raw command parameter.</param>
    /// <param name="converted">The converted parameter when the method returns <see langword="true"/>.</param>
    /// <returns><see langword="true"/> if the parameter was converted; otherwise <see langword="false"/>.</returns>
    public static bool TryConvert<T>(
        object? parameter,
        out object? converted)
    {
        try
        {
            converted = Convert<T>(parameter);
            return true;
        }
        catch (Exception ex) when (ex is InvalidCastException or FormatException or OverflowException)
        {
            converted = null;
            return false;
        }
    }
}