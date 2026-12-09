namespace Atc.XamlToolkit.XamlStyler.Processing;

/// <summary>
/// Checks that formatting changed only the layout of a XAML document: the same elements,
/// attributes (ignoring spaces, tabs, line breaks, commas and quotes in their values), text and
/// comments. A no-break space counts as content, except in a comment. Text inside
/// <c>xml:space="preserve"</c> is shown as written, so it is compared exactly, white space included.
/// Order is not compared, because the styler can reorder Grid and Canvas children, setters and
/// visual state groups.
/// </summary>
/// <remarks>
/// It is a safety net for tools that rewrite many files: a defect in the styler that loses
/// content is reported instead of written.
/// </remarks>
public static class XamlContentGuard
{
    [SuppressMessage("Security", "S5332:Using http protocol is insecure", Justification = "OK - XML namespace identifiers, not URLs.")]
    private static readonly HashSet<string> DesignTimeNamespaces = new(StringComparer.Ordinal)
    {
        "http://schemas.microsoft.com/expression/blend/2008",
        "http://schemas.openxmlformats.org/markup-compatibility/2006",
        "http://xamarin.com/schemas/2014/forms/design",
    };

    /// <summary>
    /// Returns a description of the first content difference between the two documents, or
    /// <see langword="null"/> when they hold the same content. When <paramref name="original"/>
    /// is not well-formed XML there is nothing to compare, and <see langword="null"/> is returned.
    /// </summary>
    /// <param name="original">The document before formatting.</param>
    /// <param name="formatted">The document after formatting.</param>
    /// <param name="options">The options used; design-time content is ignored when it was removed on purpose.</param>
    /// <returns>The difference, or <see langword="null"/>.</returns>
    public static string? FindDifference(
        string original,
        string formatted,
        IXamlStylerOptions options)
    {
        if (original is null)
        {
            throw new ArgumentNullException(nameof(original));
        }

        if (formatted is null)
        {
            throw new ArgumentNullException(nameof(formatted));
        }

        if (options is null)
        {
            throw new ArgumentNullException(nameof(options));
        }

        if (!TryParse(original, out var before, out _))
        {
            return null;
        }

        if (!TryParse(formatted, out var after, out var parseError))
        {
            return $"the result is not well-formed XML ({parseError})";
        }

        var ignoreDesignTime = options.RemoveDesignTimeReferences;

        return CompareCounts("element", Elements(before!, ignoreDesignTime), Elements(after!, ignoreDesignTime))
               ?? CompareCounts("attribute", Attributes(before!, ignoreDesignTime), Attributes(after!, ignoreDesignTime))
               ?? CompareCounts("text", Texts(before!), Texts(after!))
               ?? CompareCounts("comment", Comments(before!), Comments(after!));
    }

    private static bool TryParse(
        string text,
        out XDocument? document,
        out string? error)
    {
        try
        {
            document = XDocument.Parse(text, LoadOptions.None);
            error = null;
            return true;
        }
        catch (XmlException ex)
        {
            document = null;
            error = ex.Message;
            return false;
        }
    }

    private static IEnumerable<string> Elements(
        XDocument document,
        bool ignoreDesignTime)
        => document
            .Descendants()
            .Where(element => !(ignoreDesignTime && IsDesignTime(element.Name.NamespaceName)))
            .Select(element => element.Name.LocalName);

    private static IEnumerable<string> Attributes(
        XDocument document,
        bool ignoreDesignTime)
        => document
            .Descendants()
            .SelectMany(element => element
                .Attributes()
                .Where(attribute => !attribute.IsNamespaceDeclaration)
                .Where(attribute => !(ignoreDesignTime && IsDesignTime(attribute.Name.NamespaceName)))
                .Select(attribute => $"'{attribute.Name.LocalName}' on '{element.Name.LocalName}' = {Normalize(attribute.Value)}"));

    private static IEnumerable<string> Texts(XDocument document)
        => document
            .DescendantNodes()
            .OfType<XText>()
            .Select(text => IsPreserved(text) ? text.Value : Normalize(text.Value))
            .Where(text => text.Length > 0);

    // The nearest xml:space, on the parent or further up, says whether white space is kept.
    private static bool IsPreserved(XText text)
        => string.Equals(
            text.Parent?
                .AncestorsAndSelf()
                .Select(element => element.Attribute(XNamespace.Xml + "space")?.Value)
                .FirstOrDefault(value => value is not null),
            "preserve",
            StringComparison.Ordinal);

    private static IEnumerable<string> Comments(XDocument document)
        => document
            .DescendantNodes()
            .OfType<XComment>()
            .Select(comment => Normalize(comment.Value, char.IsWhiteSpace));

    private static bool IsDesignTime(string namespaceName)
        => DesignTimeNamespaces.Contains(namespaceName);

    /// <summary>
    /// Removes what the styler is allowed to change inside a value: the whitespace XML collapses
    /// (markup extension and text layout), commas (thickness separators) and quotes (markup
    /// extension quoting). Other white space, such as a no-break space, is content.
    /// </summary>
    private static string Normalize(string value)
        => Normalize(value, static c => c.IsXmlWhitespace());

    // A comment is written trimmed of all white space and does not render, so there all of it
    // is ignored.
    private static string Normalize(
        string value,
        Func<char, bool> isIgnoredWhiteSpace)
    {
        var builder = new StringBuilder(value.Length);

        foreach (var c in value.Where(c => !isIgnoredWhiteSpace(c) && c != ',' && c != '"' && c != '\''))
        {
            builder.Append(c);
        }

        return builder.ToString();
    }

    private static string? CompareCounts(
        string kind,
        IEnumerable<string> before,
        IEnumerable<string> after)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var item in before)
        {
            counts[item] = counts.TryGetValue(item, out var count) ? count + 1 : 1;
        }

        foreach (var item in after)
        {
            counts[item] = counts.TryGetValue(item, out var count) ? count - 1 : -1;
        }

        var lost = counts.FirstOrDefault(pair => pair.Value > 0);
        if (lost.Key is not null)
        {
            return $"{kind} {Describe(lost.Key)} was removed or changed";
        }

        var added = counts.FirstOrDefault(pair => pair.Value < 0);
        return added.Key is not null
            ? $"{kind} {Describe(added.Key)} was added"
            : null;
    }

    // Preserved text can hold line breaks and tabs; they are shown escaped, on one line.
    private static string Describe(string item)
    {
        var builder = new StringBuilder(item.Length);

        foreach (var c in item)
        {
            _ = c switch
            {
                '\r' => builder.Append("\\r"),
                '\n' => builder.Append("\\n"),
                '\t' => builder.Append("\\t"),
                _ => builder.Append(c),
            };
        }

        var escaped = builder.ToString();

        return escaped.Length <= 80
            ? escaped
            : escaped.Remove(77) + "...";
    }
}