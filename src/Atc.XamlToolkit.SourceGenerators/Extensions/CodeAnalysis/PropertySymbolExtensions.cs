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
}