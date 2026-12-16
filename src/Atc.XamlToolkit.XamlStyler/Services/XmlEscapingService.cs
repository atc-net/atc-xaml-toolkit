namespace Atc.XamlToolkit.XamlStyler.Services;

internal static class XmlEscapingService
{
    private static readonly Regex HtmlReservedCharRegex = new(@"&(?<entity>[\d\D][^;]{1,7});", RegexOptions.Compiled | RegexOptions.ExplicitCapture, TimeSpan.FromSeconds(5));
    private static readonly Regex HtmlReservedCharRestoreRegex = new(@"__amp__(?<entity>[\d\D][^;]{1,7})__scln__", RegexOptions.Compiled | RegexOptions.ExplicitCapture, TimeSpan.FromSeconds(5));
    private static readonly Regex XmlnsAliasesBypassRegex = new(@"xmlns(?<colonprefix>:(?<prefix>[\w.\-]+))\s*=\s*(?<quote>[""'])(?<ns>[^""']+)\k<quote>", RegexOptions.Compiled | RegexOptions.ExplicitCapture, TimeSpan.FromSeconds(5));
    private static readonly Regex XmlnsAliasesBypassRestoreRegex = new(@"xmlns:(?<prefix>[\w.\-]+)\s*=\s*""\[(\k<prefix>)\](?<ns>[^""]+)""", RegexOptions.Compiled | RegexOptions.ExplicitCapture, TimeSpan.FromSeconds(5));
    private static readonly Regex XmlnsAliasesBypassMarkRegex = new(@"xmlns:(?<prefix>[\w.\-]+)\s*=\s*""\[\k<prefix>\]", RegexOptions.Compiled | RegexOptions.ExplicitCapture, TimeSpan.FromSeconds(5));
    private static readonly Regex LineBreakRegex = new(@"\r\n|\n|\r", RegexOptions.Compiled, TimeSpan.FromSeconds(5));

    public static string EscapeDocument(string source)
    {
        source = HtmlReservedCharRegex.Replace(source, @"__amp__${entity}__scln__");
        var original = source;
        source = XmlnsAliasesBypassRegex.Replace(source, match => SelectiveXmlReplacer(original, match));
        return source;
    }

    public static string UnescapeDocument(string source)
    {
        source = HtmlReservedCharRestoreRegex.Replace(source, @"&${entity};");
        source = XmlnsAliasesBypassRestoreRegex.Replace(source, @"xmlns:${prefix}=""${ns}""");
        return source;
    }

    /// <summary>
    /// Turns an error in parsing the escaped document into one about the source: the column
    /// without the text the escaping added on that line, and the message with the source's text.
    /// </summary>
    /// <param name="exception">The error in parsing the escaped document.</param>
    /// <param name="escapedDocument">The escaped document.</param>
    /// <returns>The error for the source.</returns>
    public static XmlException ToSourceException(
        XmlException exception,
        string escapedDocument)
    {
        var lineNumber = exception.LineNumber;
        var linePosition = exception.LinePosition;

        if (lineNumber <= 0)
        {
            return new XmlException(UnescapeDocument(exception.Message), exception);
        }

        // The message ends with the position, in the runtime's language: take it off, as the
        // constructor adds the position it is given.
        var message = exception.Message;
        var positionSuffix = new XmlException(string.Empty, innerException: null, lineNumber, linePosition).Message.Trim();
        if (message.EndsWith(positionSuffix, StringComparison.Ordinal))
        {
            message = message.Substring(0, message.Length - positionSuffix.Length).TrimEnd();
        }

        var lines = LineBreakRegex.Split(escapedDocument);
        if (linePosition > 0 && lineNumber <= lines.Length)
        {
            var line = lines[lineNumber - 1];
            linePosition -= CountAddedCharacters(line.Substring(0, Math.Min(linePosition - 1, line.Length)));
        }

        return new XmlException(UnescapeDocument(message), exception, lineNumber, linePosition);
    }

    /// <summary>
    /// '&amp;' became __amp__ (6 more characters) and ';' became __scln__ (7 more) in each entity
    /// reference; each xmlns:prefix value got [prefix] at its start.
    /// </summary>
    private static int CountAddedCharacters(string escapedText)
    {
        var added = (CountOccurrences(escapedText, "__amp__") * 6) +
                    (CountOccurrences(escapedText, "__scln__") * 7);

        foreach (Match match in XmlnsAliasesBypassMarkRegex.Matches(escapedText))
        {
            added += match.Groups["prefix"].Length + 2;
        }

        return added;
    }

    private static int CountOccurrences(
        string text,
        string value)
    {
        var count = 0;
        var index = text.IndexOf(value, StringComparison.Ordinal);

        while (index >= 0)
        {
            count++;
            index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal);
        }

        return count;
    }

    internal static string RestoreXmlnsAliasesBypass(string source) =>
        XmlnsAliasesBypassRestoreRegex.Replace(source, @"xmlns:${prefix}=""${ns}""");

    /// <summary>
    /// True when the position is inside a comment or inside the quotes of an attribute
    /// value. Text there that looks like an xmlns declaration is not one.
    /// </summary>
    private static bool IsInsideCommentOrAttributeValue(
        string source,
        int index)
    {
        // A raw '<' cannot occur inside an attribute value, so the last one starts the tag
        // or comment the position belongs to.
        var start = source.LastIndexOf('<', index);
        if (start < 0)
        {
            return false;
        }

        if (string.CompareOrdinal(source, start, "<!--", 0, 4) == 0)
        {
            return source.IndexOf("-->", start, index - start, StringComparison.Ordinal) < 0;
        }

        var openQuote = '\0';

        for (var i = start; i < index; i++)
        {
            var c = source[i];

            if (openQuote == '\0')
            {
                if (c is '"' or '\'')
                {
                    openQuote = c;
                }
            }
            else if (c == openQuote)
            {
                openQuote = '\0';
            }
        }

        return openQuote != '\0';
    }

    private static string SelectiveXmlReplacer(
        string source,
        Match match)
    {
        if (IsInsideCommentOrAttributeValue(source, match.Index))
        {
            return match.Value;
        }

        // Allow partial xmlns definitions in comments to not break anything.
        // See https://github.com/Xavalon/XamlStyler/issues/426
        if (match.Captures.Count == 1
            && match.Captures[0].Value.ContainsOrdinal("-->"))
        {
            return match.Captures[0].Value;
        }

        return XmlnsAliasesBypassRegex.Replace(match.Value, @"xmlns${colonprefix}=""[${prefix}]${ns}""");
    }
}