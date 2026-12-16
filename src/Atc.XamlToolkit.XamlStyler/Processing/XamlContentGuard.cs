namespace Atc.XamlToolkit.XamlStyler.Processing;

/// <summary>
/// Checks that formatting changed only the layout of a XAML document: the same elements and
/// attributes (by name and namespace, so <c>x:Name</c> and <c>Name</c> differ; spaces, tabs, line
/// breaks, commas and quotes in attribute values are ignored), text (spaces, tabs and line breaks
/// count as one space) and comments. A no-break space counts as content, except in a comment.
/// In an element with an inline element (<c>Run</c>, <c>Span</c>, <c>Bold</c>, <c>Italic</c>,
/// <c>Underline</c>, <c>Hyperlink</c>, <c>LineBreak</c>, <c>InlineUIContainer</c>) among its
/// children, the content is text: white space between its children is shown, so a space added or
/// removed there is a difference. Text inside <c>xml:space="preserve"</c> is shown as written, so
/// it is compared exactly, white space included. Order is not compared, because the styler can
/// reorder Grid and Canvas children, setters and visual state groups.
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
    /// Matched on the exact local name, in any namespace: the guard keeps a list of its own, so
    /// a type missing from the styler's list of inline collections is still caught here.
    /// </summary>
    private static readonly HashSet<string> InlineElementNames = new(StringComparer.Ordinal)
    {
        "Run",
        "Span",
        "Bold",
        "Italic",
        "Underline",
        "Hyperlink",
        "LineBreak",
        "InlineUIContainer",
    };

    /// <summary>
    /// Returns a description of the first content difference between the two documents, or
    /// <see langword="null"/> when they hold the same content. When <paramref name="original"/>
    /// is not well-formed XML, the result cannot be checked against it, and a description that
    /// says so is returned: <see langword="null"/> always means the content was compared.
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

        // The styler reads entity references as text, so it also formats a document that is not
        // well-formed, such as one with "&nbsp;". Such a result is never reported as unchanged content.
        if (!TryParse(original, out var before, out var originalParseError))
        {
            return $"the original is not well-formed XML ({originalParseError}), so the result could not be checked";
        }

        if (!TryParse(formatted, out var after, out var parseError))
        {
            return $"the result is not well-formed XML ({parseError})";
        }

        var ignoreDesignTime = options.RemoveDesignTimeReferences;

        return CompareCounts("element", Elements(before!, ignoreDesignTime), Elements(after!, ignoreDesignTime))
               ?? CompareCounts("attribute", Attributes(before!, ignoreDesignTime), Attributes(after!, ignoreDesignTime))
               ?? CompareCounts("text", Texts(before!), Texts(after!))
               ?? CompareCounts("inline content", InlineContents(before!), InlineContents(after!))
               ?? CompareCounts("comment", Comments(before!), Comments(after!));
    }

    /// <summary>
    /// White space between elements is kept: between inline elements it is shown.
    /// </summary>
    private static bool TryParse(
        string text,
        out XDocument? document,
        out string? error)
    {
        try
        {
            document = XDocument.Parse(text, LoadOptions.PreserveWhitespace);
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

    /// <summary>
    /// Names are compared with their namespace ("{namespace}Name") and described as written ("x:Name").
    /// </summary>
    private static IEnumerable<(string Key, string Description)> Elements(
        XDocument document,
        bool ignoreDesignTime)
        => document
            .Descendants()
            .Where(element => !(ignoreDesignTime && IsDesignTime(element.Name.NamespaceName)))
            .Select(element => (element.Name.ToString(), WrittenName(element.Name, element)));

    private static IEnumerable<(string Key, string Description)> Attributes(
        XDocument document,
        bool ignoreDesignTime)
        => document
            .Descendants()
            .SelectMany(element => element
                .Attributes()
                .Where(attribute => !attribute.IsNamespaceDeclaration)
                .Where(attribute => !(ignoreDesignTime && IsDesignTime(attribute.Name.NamespaceName)))
                .Select(attribute => (
                    $"'{attribute.Name.ToString()}' on '{element.Name.ToString()}' = {Normalize(attribute.Value)}",
                    $"'{WrittenName(attribute.Name, element)}' on '{WrittenName(element.Name, element)}' = {Normalize(attribute.Value)}")));

    private static IEnumerable<(string Key, string Description)> Texts(
        XDocument document)
        => document
            .DescendantNodes()
            .OfType<XText>()
            .Select(text => IsPreserved(text) ? text.Value : CollapseWhiteSpace(text.Value))
            .Where(text => text.Length > 0)
            .Select(text => (text, text));

    /// <summary>
    /// An element with an inline element among its children holds text, so white space between
    /// its children is shown, as one space. Each child element stands for itself here (its own
    /// content is compared on its own); a comment is not shown, so the text on both sides joins.
    /// </summary>
    private static IEnumerable<(string Key, string Description)> InlineContents(
        XDocument document)
        => document
            .Descendants()
            .Where(element => element.Elements().Any(child => InlineElementNames.Contains(child.Name.LocalName)))
            .Select(element => (
                $"{element.Name.ToString()} = {InlineContent(element, child => child.Name.ToString())}",
                $"of '{WrittenName(element.Name, element)}' = {InlineContent(element, child => WrittenName(child.Name, child))}"));

    private static string InlineContent(
        XElement element,
        Func<XElement, string> nameOf)
    {
        var builder = new StringBuilder();

        foreach (var node in element.Nodes())
        {
            if (node is XText text)
            {
                builder.Append(text.Value);
            }
            else if (node is XElement child)
            {
                builder.Append('<').Append(nameOf(child)).Append(" />");
            }
        }

        return CollapseWhiteSpace(builder.ToString());
    }

    private static string WrittenName(
        XName name,
        XElement scope)
    {
        if (name.Namespace == XNamespace.None)
        {
            return name.LocalName;
        }

        var prefix = scope.GetPrefixOfNamespace(name.Namespace);
        return string.IsNullOrEmpty(prefix)
            ? name.LocalName
            : $"{prefix}:{name.LocalName}";
    }

    /// <summary>
    /// The nearest xml:space, on the parent or further up, says whether white space is kept.
    /// </summary>
    private static bool IsPreserved(XText text)
        => string.Equals(
            text.Parent?
                .AncestorsAndSelf()
                .Select(element => element.Attribute(XNamespace.Xml + "space")?.Value)
                .FirstOrDefault(value => value is not null),
            "preserve",
            StringComparison.Ordinal);

    private static IEnumerable<(string Key, string Description)> Comments(
        XDocument document)
        => document
            .DescendantNodes()
            .OfType<XComment>()
            .Select(comment => Normalize(comment.Value, char.IsWhiteSpace))
            .Select(comment => (comment, comment));

    private static bool IsDesignTime(string namespaceName)
        => DesignTimeNamespaces.Contains(namespaceName);

    /// <summary>
    /// Removes what the styler is allowed to change inside an attribute value: the whitespace XML
    /// collapses (markup extension layout), commas (thickness separators) and quotes (markup
    /// extension quoting). Other white space, such as a no-break space, is content.
    /// </summary>
    private static string Normalize(string value)
        => Normalize(value, static c => c.IsXmlWhitespace());

    /// <summary>
    /// A comment is written trimmed of all white space and does not render, so there all of it
    /// is ignored.
    /// </summary>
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

    /// <summary>
    /// Makes each run of spaces, tabs and line breaks one space, as XAML shows text, and removes
    /// it at the start and the end, where the styler adds and removes line breaks. Other white
    /// space, such as a no-break space, is content.
    /// </summary>
    private static string CollapseWhiteSpace(string value)
    {
        var builder = new StringBuilder(value.Length);
        var afterWhiteSpace = false;

        foreach (var c in value)
        {
            if (c.IsXmlWhitespace())
            {
                afterWhiteSpace = true;
                continue;
            }

            if (afterWhiteSpace && builder.Length > 0)
            {
                builder.Append(' ');
            }

            builder.Append(c);
            afterWhiteSpace = false;
        }

        return builder.ToString();
    }

    private static string? CompareCounts(
        string kind,
        IEnumerable<(string Key, string Description)> before,
        IEnumerable<(string Key, string Description)> after)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        var descriptions = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var (key, description) in before)
        {
            counts[key] = counts.TryGetValue(key, out var count) ? count + 1 : 1;
            descriptions[key] = description;
        }

        foreach (var (key, description) in after)
        {
            counts[key] = counts.TryGetValue(key, out var count) ? count - 1 : -1;
            descriptions[key] = description;
        }

        var lost = counts.FirstOrDefault(pair => pair.Value > 0);
        if (lost.Key is not null)
        {
            return $"{kind} {Describe(descriptions[lost.Key])} was removed or changed";
        }

        var added = counts.FirstOrDefault(pair => pair.Value < 0);
        return added.Key is not null
            ? $"{kind} {Describe(descriptions[added.Key])} was added"
            : null;
    }

    /// <summary>
    /// Preserved text can hold line breaks and tabs; they are shown escaped, on one line.
    /// </summary>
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