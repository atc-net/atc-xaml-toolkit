namespace Atc.XamlToolkit.SourceGenerators.Extensions.CodeAnalysis;

internal static class TypedConstantExtensions
{
    /// <summary>
    /// Writes an attribute argument as a C# expression. An enum value is written with
    /// <c>global::</c> and the namespace of its type, so that a namespace of the consumer cannot
    /// take its place: as its member, as the flag members it is made of, or else as a cast of
    /// the number.
    /// </summary>
    /// <param name="typedConstant">The argument.</param>
    /// <returns>The C# expression.</returns>
    public static string ToQualifiedCSharpString(
        this TypedConstant typedConstant)
    {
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

    private static ulong ToBits(object value)
        => value is ulong unsignedValue
            ? unsignedValue
            : unchecked((ulong)Convert.ToInt64(value, CultureInfo.InvariantCulture));

    private static bool IsFlagsEnum(this INamedTypeSymbol enumType)
        => enumType
            .GetAttributes()
            .Any(x => x.AttributeClass?.ToDisplayString() == "System.FlagsAttribute");
}