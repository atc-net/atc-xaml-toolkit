namespace Atc.XamlToolkit.SourceGenerators.Extensions.CodeAnalysis;

internal static class TypedConstantExtensions
{
    /// <summary>
    /// Writes an attribute argument as a C# expression. An enum value is written with
    /// <c>global::</c> and the namespace of its type, so that a namespace of the consumer cannot
    /// take its place: as its member, as the flag members it is made of, or else as a cast of
    /// the number. A float or double keeps its type, so that it can be passed to a parameter of
    /// that type or boxed as one.
    /// </summary>
    /// <param name="typedConstant">The argument.</param>
    /// <returns>The C# expression.</returns>
    public static string ToQualifiedCSharpString(
        this TypedConstant typedConstant)
    {
        switch (typedConstant)
        {
            case { Kind: TypedConstantKind.Primitive, Value: float floatValue }:
                return ToFloatExpression(floatValue);
            case { Kind: TypedConstantKind.Primitive, Value: double doubleValue }:
                return ToDoubleExpression(doubleValue);
        }

        if (typedConstant is not
            {
                Kind: TypedConstantKind.Enum,
                Type: INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType,
                Value: { } value,
            })
        {
            return typedConstant.ToCSharpString();
        }

        var typeName = enumType.ToFullyQualifiedTypeName();
        var bits = ToBits(value);
        var members = enumType
            .GetMembers()
            .OfType<IFieldSymbol>()
            .Where(x => x is { HasConstantValue: true, ConstantValue: not null })
            .Select(x => (x.Name, Bits: ToBits(x.ConstantValue!)))
            .ToList();

        foreach (var member in members)
        {
            if (member.Bits == bits)
            {
                return $"{typeName}.{member.Name}";
            }
        }

        if (bits != 0 && enumType.IsFlagsEnum())
        {
            var flags = members
                .Where(x => x.Bits != 0 && (bits & x.Bits) == x.Bits)
                .ToList();

            if (flags.Aggregate(0UL, (all, x) => all | x.Bits) == bits)
            {
                return string.Join(" | ", flags.Select(x => $"{typeName}.{x.Name}"));
            }
        }

        return $"({typeName})({Convert.ToString(value, CultureInfo.InvariantCulture)})";
    }

    private static string ToFloatExpression(float value)
    {
        if (float.IsNaN(value))
        {
            return "float.NaN";
        }

        if (float.IsPositiveInfinity(value))
        {
            return "float.PositiveInfinity";
        }

        if (float.IsNegativeInfinity(value))
        {
            return "float.NegativeInfinity";
        }

        // The shortest text that reads back as the same value. "R" is not used: it does not
        // always round-trip on .NET Framework, where Visual Studio runs the generator.
        var text = value.ToString("G7", CultureInfo.InvariantCulture);

        // Compared bit for bit: the text must read back as exactly this value.
        if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ||
            BitConverter.DoubleToInt64Bits(parsed) != BitConverter.DoubleToInt64Bits(value))
        {
            text = value.ToString("G9", CultureInfo.InvariantCulture);
        }

        return text + "F";
    }

    private static string ToDoubleExpression(double value)
    {
        if (double.IsNaN(value))
        {
            return "double.NaN";
        }

        if (double.IsPositiveInfinity(value))
        {
            return "double.PositiveInfinity";
        }

        if (double.IsNegativeInfinity(value))
        {
            return "double.NegativeInfinity";
        }

        var text = value.ToString("G15", CultureInfo.InvariantCulture);

        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ||
            BitConverter.DoubleToInt64Bits(parsed) != BitConverter.DoubleToInt64Bits(value))
        {
            text = value.ToString("G17", CultureInfo.InvariantCulture);
        }

        // Without a decimal point or an exponent the number would be read as an integer.
        return text.IndexOfAny(['.', 'E']) >= 0
            ? text
            : text + "D";
    }

    private static ulong ToBits(object value)
        => value is ulong unsignedValue
            ? unsignedValue
            : unchecked((ulong)Convert.ToInt64(value, CultureInfo.InvariantCulture));

    private static bool IsFlagsEnum(this INamedTypeSymbol enumType)
        => enumType
            .GetAttributes()
            .Any(x => x.AttributeClass?.ToDisplayString() == "System.FlagsAttribute");
}