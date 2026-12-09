namespace Atc.XamlToolkit.SourceGenerators.Extensions.CodeAnalysis;

internal static class SymbolExtensions
{
    private const string ObsoleteAttributeFullName = "System.ObsoleteAttribute";

    public static bool IsObsolete(this ISymbol symbol)
        => symbol
            .GetAttributes()
            .Any(IsObsoleteAttribute);

    /// <summary>
    /// Writes the symbol's <c>[Obsolete]</c> attribute, without the brackets, with <c>global::</c>
    /// and its namespace, so that it needs no using directive in a generated file.
    /// </summary>
    /// <param name="symbol">The symbol.</param>
    /// <returns>The attribute, or null when the symbol is not obsolete.</returns>
    public static string? GetObsoleteAttribute(this ISymbol symbol)
    {
        var attribute = symbol
            .GetAttributes()
            .FirstOrDefault(IsObsoleteAttribute);

        if (attribute is null)
        {
            return null;
        }

        var arguments = attribute.ConstructorArguments
            .Select(x => x.ToQualifiedCSharpString())
            .Concat(attribute.NamedArguments.Select(x => $"{x.Key} = {x.Value.ToQualifiedCSharpString()}"))
            .ToList();

        return arguments.Count == 0
            ? "global::System.Obsolete"
            : $"global::System.Obsolete({string.Join(", ", arguments)})";
    }

    private static bool IsObsoleteAttribute(AttributeData attribute)
        => attribute.AttributeClass?.ToDisplayString() == ObsoleteAttributeFullName;
}