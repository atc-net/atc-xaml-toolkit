namespace Atc.XamlToolkit.SourceGenerators;

/// <summary>
/// The names of the <c>PropertyDefaultValueConstants</c> constants, and which of them each
/// numeric type has.
/// </summary>
internal static class DefaultValueConstants
{
    private static readonly string[] IntegerConstants =
    [
        "MaxValue",
        "MinValue",
    ];

    private static readonly string[] DecimalConstants =
    [
        "MaxValue",
        "MinValue",
        "MinusOne",
        "One",
        "Zero",
    ];

    private static readonly string[] FloatingPointConstants =
    [
        "MaxValue",
        "MinValue",
        "NaN",
        "NegativeInfinity",
        "NegativeZero",
        "E",
        "Epsilon",
        "Pi",
        "PositiveInfinity",
        "Tau",
    ];

    /// <summary>
    /// Tells whether the numeric type has the constant, as in <c>double.NaN</c>.
    /// </summary>
    /// <param name="typeKeyword">The C# keyword of the type, such as <c>uint</c>.</param>
    /// <param name="value">The default value as written.</param>
    /// <returns><see langword="true"/> when <c>typeKeyword.value</c> is a constant.</returns>
    public static bool IsConstantOf(
        string typeKeyword,
        string value)
        => GetConstantsOf(typeKeyword) is { } constants &&
           Array.IndexOf(constants, value) >= 0;

    /// <summary>
    /// Tells whether the value names a <c>PropertyDefaultValueConstants</c> constant that the
    /// numeric type does not have, such as <c>NaN</c> on a <c>uint</c>.
    /// </summary>
    /// <param name="typeKeyword">The C# keyword of the type, such as <c>uint</c>.</param>
    /// <param name="value">The default value as written.</param>
    /// <returns><see langword="true"/> for a constant name the numeric type lacks.</returns>
    public static bool IsMissingOn(
        string typeKeyword,
        string value)
        => GetConstantsOf(typeKeyword) is { } constants &&
           Array.IndexOf(constants, value) < 0 &&
           (Array.IndexOf(FloatingPointConstants, value) >= 0 || Array.IndexOf(DecimalConstants, value) >= 0);

    /// <summary>
    /// Gets the constants the numeric type has, separated by commas.
    /// </summary>
    /// <param name="typeKeyword">The C# keyword of the type, such as <c>uint</c>.</param>
    /// <returns>The constant names, or an empty string for a type that is not a number.</returns>
    public static string DescribeConstantsOf(string typeKeyword)
        => GetConstantsOf(typeKeyword) is { } constants
            ? string.Join(", ", constants)
            : string.Empty;

    private static string[]? GetConstantsOf(string typeKeyword)
        => typeKeyword switch
        {
            "double" or "float" => FloatingPointConstants,
            "decimal" => DecimalConstants,
            "byte" or "sbyte" or "short" or "ushort" or "int" or "uint" or "long" or "ulong" or "nint" or "nuint" => IntegerConstants,
            _ => null,
        };
}