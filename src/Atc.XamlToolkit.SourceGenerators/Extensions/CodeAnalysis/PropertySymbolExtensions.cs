// ReSharper disable InvertIf
// ReSharper disable ForeachCanBeConvertedToQueryUsingAnotherGetEnumerator
// ReSharper disable ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
namespace Atc.XamlToolkit.SourceGenerators.Extensions.CodeAnalysis;

internal static class PropertySymbolExtensions
{
    public static List<string> ExtractPropertyAttributes(
        this IPropertySymbol propertySymbol,
        ISet<string> requiredNamespaces,
        INamedTypeSymbol? targetClass = null)
    {
        var attributes = new List<string>();

        foreach (var syntaxRef in propertySymbol.DeclaringSyntaxReferences)
        {
            if (syntaxRef.GetSyntax() is PropertyDeclarationSyntax propertyDeclaration)
            {
                propertySymbol.AddAttributesToCopy(
                    propertyDeclaration.AttributeLists,
                    attributes,
                    requiredNamespaces,
                    targetClass: targetClass);
            }
        }

        return attributes;
    }

    public static List<string>? ExtractPropertyDocumentationComments(
        this IPropertySymbol propertySymbol)
    {
        var documentationComments = new List<string>();

        foreach (var syntaxRef in propertySymbol.DeclaringSyntaxReferences)
        {
            var syntax = syntaxRef.GetSyntax();
            if (syntax is PropertyDeclarationSyntax propertyDeclaration)
            {
                // Get leading trivia which contains documentation comments
                var leadingTrivia = propertyDeclaration.GetLeadingTrivia();
                foreach (var trivia in leadingTrivia)
                {
                    if (trivia.Kind() is SyntaxKind.SingleLineDocumentationCommentTrivia
                        or SyntaxKind.MultiLineDocumentationCommentTrivia)
                    {
                        // Get the full text of the documentation comment
                        var commentText = trivia
                            .ToFullString()
                            .Trim();
                        if (!string.IsNullOrWhiteSpace(commentText))
                        {
                            documentationComments.Add(commentText);
                        }
                    }
                }
            }
        }

        return documentationComments.Count > 0
            ? documentationComments
            : null;
    }

    /// <summary>
    /// Tells whether the generator can write the implementation of a partial property: the defining declaration of an
    /// instance property, with no implementation of the user's, that is not an indexer, returns no reference, and has
    /// a <c>get</c> and a <c>set</c> accessor.
    /// </summary>
    /// <param name="propertySymbol">The property.</param>
    /// <returns><see langword="true"/> when the generator can implement the property.</returns>
    public static bool IsImplementablePartialDefinition(
        this IPropertySymbol propertySymbol)
        => propertySymbol is
        {
            IsPartialDefinition: true,
            PartialImplementationPart: null,
            IsStatic: false,
            IsIndexer: false,
            RefKind: RefKind.None,
            GetMethod: not null,
            SetMethod.IsInitOnly: false,
        };

    /// <summary>
    /// Tells whether the generator can write the implementation of a partial property whose value is kept elsewhere,
    /// such as in a dependency property: the defining declaration of an instance property, with no implementation of the
    /// user's, that is not an indexer, returns no reference, and has a <c>get</c> accessor and no <c>init</c> accessor.
    /// </summary>
    /// <param name="propertySymbol">The property.</param>
    /// <returns><see langword="true"/> when the generator can implement the property.</returns>
    public static bool IsImplementableWithoutBackingField(
        this IPropertySymbol propertySymbol)
        => propertySymbol is { IsPartialDefinition: true, PartialImplementationPart: null, IsStatic: false, IsIndexer: false, RefKind: RefKind.None, GetMethod: not null } &&
           propertySymbol.SetMethod is not { IsInitOnly: true };

    /// <summary>
    /// Gets the declaration of a partial property, when it is written in C# 14 or later: the implementation the
    /// generator writes keeps the value in the <c>field</c> keyword's backing field.
    /// </summary>
    /// <param name="propertySymbol">The partial property's definition.</param>
    /// <returns>The declaration, or <see langword="null"/> before C# 14.</returns>
    public static PropertyDeclarationSyntax? GetDeclarationThatCanUseFieldKeyword(
        this IPropertySymbol propertySymbol)
        => propertySymbol.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is PropertyDeclarationSyntax declaration &&
           declaration.SyntaxTree.Options is CSharpParseOptions { LanguageVersion: >= LanguageVersion.CSharp14 }
            ? declaration
            : null;

    /// <summary>
    /// Gets the modifiers of an accessor of a property declaration as written, such as <c>private</c> or
    /// <c>protected internal</c>; empty when the accessor has none or is not there.
    /// </summary>
    /// <param name="declaration">The property declaration.</param>
    /// <param name="accessorKind">The kind of the accessor.</param>
    /// <returns>The modifiers, separated by a space.</returns>
    public static string GetAccessorModifiers(
        this PropertyDeclarationSyntax declaration,
        SyntaxKind accessorKind)
    {
        if (declaration.AccessorList is null)
        {
            return string.Empty;
        }

        foreach (var accessor in declaration.AccessorList.Accessors)
        {
            if (accessor.IsKind(accessorKind))
            {
                return string.Join(" ", accessor.Modifiers.Select(static modifier => modifier.Text));
            }
        }

        return string.Empty;
    }

    /// <summary>
    /// Gets the modifiers of a property declaration as written, without <c>partial</c>, each followed by a space,
    /// such as <c>"public required "</c>.
    /// </summary>
    /// <param name="declaration">The property declaration.</param>
    /// <returns>The modifiers.</returns>
    public static string GetModifiersWithoutPartial(
        this PropertyDeclarationSyntax declaration)
    {
        var modifiers = new StringBuilder();

        foreach (var modifier in declaration.Modifiers)
        {
            if (!modifier.IsKind(SyntaxKind.PartialKeyword))
            {
                modifiers.Append(modifier.Text).Append(' ');
            }
        }

        return modifiers.ToString();
    }
}