namespace Atc.XamlToolkit.SourceGenerators.Extensions.CodeAnalysis;

internal static class AttributeSyntaxExtensions
{
    /// <summary>
    /// Returns the bare attribute identifier with no generic type-argument suffix.
    /// <c>[Foo]</c> resolves to <c>"Foo"</c>; <c>[Foo&lt;T&gt;]</c> resolves to <c>"Foo"</c>;
    /// <c>[Ns.Foo]</c> resolves to <c>"Foo"</c>. An alias declared by a <c>using</c> directive
    /// of the same file resolves to the name of the type it stands for: with
    /// <c>using Bar = Ns.FooAttribute;</c>, <c>[Bar]</c> resolves to <c>"FooAttribute"</c>.
    /// Used where an attribute is found by the name it is written with, because it need not
    /// resolve: <c>[RoutedEvent]</c> on WinUI and Avalonia. Every other attribute is found by its
    /// full name, with <c>ForAttributeWithMetadataName</c>.
    /// </summary>
    /// <remarks>
    /// A <c>global using</c> alias declared in another file is not seen: only the file of the
    /// attribute is read.
    /// </remarks>
    /// <param name="attribute">The attribute syntax to inspect.</param>
    /// <returns>The bare identifier (e.g., <c>"ObservableProperty"</c>).</returns>
    public static string GetSimpleAttributeName(this AttributeSyntax attribute)
        => attribute.Name is IdentifierNameSyntax identifierName &&
           FindAliasTarget(attribute, identifierName.Identifier.Text) is { } aliasTarget
            ? GetLastName(aliasTarget)
            : GetLastName(attribute.Name);

    private static string GetLastName(TypeSyntax name)
        => name switch
        {
            // A name written with its namespace: only the last part is the attribute name.
            QualifiedNameSyntax qualifiedName => GetLastName(qualifiedName.Right),
            AliasQualifiedNameSyntax aliasQualifiedName => GetLastName(aliasQualifiedName.Name),
            GenericNameSyntax genericName => genericName.Identifier.Text,
            _ => name.ToString(),
        };

    /// <summary>
    /// The type a using alias of that name stands for, in the namespace declarations around
    /// the attribute or at the top of its file, the nearest first.
    /// </summary>
    private static TypeSyntax? FindAliasTarget(
        SyntaxNode node,
        string name)
    {
        foreach (var ancestor in node.Ancestors())
        {
            var usings = ancestor switch
            {
                BaseNamespaceDeclarationSyntax namespaceDeclaration => namespaceDeclaration.Usings,
                CompilationUnitSyntax compilationUnit => compilationUnit.Usings,
                _ => default,
            };

            foreach (var usingDirective in usings)
            {
                if (usingDirective.Alias?.Name.Identifier.Text == name)
                {
                    return usingDirective.NamespaceOrType;
                }
            }
        }

        return null;
    }
}