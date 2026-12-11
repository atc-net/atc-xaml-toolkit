namespace Atc.XamlToolkit.SourceGenerators.Extensions.CodeAnalysis;

internal static class SymbolExtensions
{
    private const string ObsoleteAttributeFullName = "System.ObsoleteAttribute";
    private const string CompilerGeneratedAttributeFullName = "System.Runtime.CompilerServices.CompilerGeneratedAttribute";

    /// <summary>
    /// Determines whether the compiler wrote the member, as it writes <c>Equals</c>, <c>ToString</c>,
    /// <c>Deconstruct</c> and <c>&lt;Clone&gt;$</c> for a record. In the compilation such a member is
    /// implicitly declared; read from another assembly it is not, but carries <c>[CompilerGenerated]</c>.
    /// </summary>
    /// <param name="symbol">The symbol.</param>
    /// <returns>True when the compiler wrote the member; otherwise, false.</returns>
    public static bool IsCompilerGenerated(this ISymbol symbol)
        => symbol.IsImplicitlyDeclared ||
           symbol
               .GetAttributes()
               .Any(a => a.AttributeClass?.ToDisplayString() == CompilerGeneratedAttributeFullName);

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

    /// <summary>
    /// Tells whether a member of a base class can be used from a class derived from it in the
    /// given assembly: it is public or protected, or internal to that assembly.
    /// </summary>
    /// <param name="member">The member of the base class.</param>
    /// <param name="assembly">The assembly of the derived class.</param>
    /// <returns>True when the derived class can use the member.</returns>
    public static bool IsVisibleToDerivedClass(
        this ISymbol member,
        IAssemblySymbol assembly)
        => member.DeclaredAccessibility switch
        {
            Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal => true,
            Accessibility.Internal or Accessibility.ProtectedAndInternal =>
                SymbolEqualityComparer.Default.Equals(member.ContainingAssembly, assembly),
            _ => false,
        };

    private static bool IsObsoleteAttribute(AttributeData attribute)
        => attribute.AttributeClass?.ToDisplayString() == ObsoleteAttributeFullName;
}