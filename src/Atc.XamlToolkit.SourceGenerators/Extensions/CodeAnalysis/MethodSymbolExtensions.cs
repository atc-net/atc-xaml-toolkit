// ReSharper disable InvertIf
namespace Atc.XamlToolkit.SourceGenerators.Extensions.CodeAnalysis;

internal static class MethodSymbolExtensions
{
    /// <summary>
    /// XML doc elements that only make sense on a method. They are stripped when the
    /// method's docs are copied to a generated property: &lt;param&gt; and &lt;typeparam&gt;
    /// would raise CS1572 / CS1711 there, and &lt;returns&gt; has no meaning on a property.
    /// </summary>
    private static readonly string[] MethodOnlyDocumentationElements =
    [
        "param",
        "typeparam",
        "returns",
    ];

    /// <summary>
    /// &lt;paramref&gt;/&lt;typeparamref&gt; would raise CS1734 / CS1735 on the generated property,
    /// so they are rewritten to &lt;c&gt;name&lt;/c&gt;.
    /// </summary>
    private static readonly Regex ParameterReferenceRegex = new(
        """<(?:paramref|typeparamref)\s+name\s*=\s*["'](?<name>[^"']*)["']\s*/>""",
        RegexOptions.ExplicitCapture | RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1));

    /// <summary>
    /// Gets what tells the method apart from its overloads: the number of type parameters,
    /// and the type of each parameter and whether it is passed by reference.
    /// </summary>
    /// <param name="methodSymbol">The method.</param>
    /// <returns>A text that is the same for two methods that cannot overload each other.</returns>
    public static string GetSignatureKey(this IMethodSymbol methodSymbol)
    {
        var parameters = methodSymbol.Parameters.Select(p =>
            (p.RefKind == RefKind.None ? string.Empty : "&") +
            p.Type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));

        return $"{methodSymbol.Arity.ToString(CultureInfo.InvariantCulture)}({string.Join(",", parameters)})";
    }

    public static List<string>? ExtractDocumentationComments(
        this IMethodSymbol methodSymbol)
    {
        var documentationComments = new List<string>();

        // Extract documentation comments from the syntax tree
        foreach (var syntaxRef in methodSymbol.DeclaringSyntaxReferences)
        {
            if (syntaxRef.GetSyntax() is not MethodDeclarationSyntax methodDeclaration)
            {
                continue;
            }

            // Get leading trivia which contains documentation comments
            var leadingTrivia = methodDeclaration.GetLeadingTrivia();
            foreach (var trivia in leadingTrivia)
            {
                if (trivia.Kind() is SyntaxKind.SingleLineDocumentationCommentTrivia
                    or SyntaxKind.MultiLineDocumentationCommentTrivia)
                {
                    // Get the full text of the documentation comment
                    var commentText = RemoveMethodOnlyDocumentationElements(
                            trivia.ToFullString())
                        .Trim();
                    commentText = ParameterReferenceRegex.Replace(
                        commentText,
                        "<c>${name}</c>");
                    if (!string.IsNullOrWhiteSpace(commentText))
                    {
                        documentationComments.Add(commentText);
                    }
                }
            }
        }

        return documentationComments.Count > 0
            ? documentationComments
            : null;
    }

    /// <summary>
    /// Removes the lines that hold a method-only element (for example <c>&lt;param&gt;</c>),
    /// including the continuation lines of an element that spans several lines.
    /// </summary>
    private static string RemoveMethodOnlyDocumentationElements(
        string commentText)
    {
        var lines = commentText.Split('\n');
        var keptLines = new List<string>(lines.Length);
        string? closingTagToSkipUntil = null;

        foreach (var line in lines)
        {
            if (closingTagToSkipUntil is not null)
            {
                if (line.Contains(closingTagToSkipUntil))
                {
                    closingTagToSkipUntil = null;
                }

                continue;
            }

            var elementName = GetMethodOnlyElementName(line);
            if (elementName is null)
            {
                keptLines.Add(line);
                continue;
            }

            var closingTag = $"</{elementName}>";
            if (!line.Contains(closingTag) &&
                !line.TrimEnd().EndsWith("/>", StringComparison.Ordinal))
            {
                closingTagToSkipUntil = closingTag;
            }
        }

        return string.Join("\n", keptLines);
    }

    private static string? GetMethodOnlyElementName(string line)
    {
        var content = line.TrimStart();
        if (!content.StartsWith("///", StringComparison.Ordinal))
        {
            return null;
        }

        content = content.Substring(3).TrimStart();

        foreach (var elementName in MethodOnlyDocumentationElements)
        {
            var startTag = $"<{elementName}";
            if (content.StartsWith(startTag, StringComparison.Ordinal) &&
                content.Length > startTag.Length &&
                content[startTag.Length] is ' ' or '>' or '/')
            {
                return elementName;
            }
        }

        return null;
    }
}