namespace Atc.XamlToolkit.XamlStyler.Extensions;

internal static class StringExtensions
{
    private static readonly Dictionary<string, string> EscapedCharacters = new(StringComparer.Ordinal)
    {
        ["&"] = "&amp;",
        ["<"] = "&lt;",
        [">"] = "&gt;",
        ["\""] = "&quot;",
    };

    /// <summary>
    /// Escapes the characters that are reserved in XML.
    /// </summary>
    /// <param name="input">The text to encode.</param>
    /// <param name="unescapedCharacters">
    /// The reserved characters to leave as they are. <see langword="null"/> leaves ALL of them
    /// as they are - it does not mean "escape everything". Text nodes are encoded that way:
    /// the entities of the document are masked before it is parsed and restored afterwards,
    /// so they must not be escaped a second time here.
    /// </param>
    /// <param name="ignoreCarrier">If true, line breaks are kept; otherwise they are written as character references.</param>
    /// <returns>The encoded text.</returns>
    public static string ToXmlEncodedString(
        this string input,
        ISet<char>? unescapedCharacters = null,
        bool ignoreCarrier = false)
    {
        var buffer = new StringBuilder(input);

        if (unescapedCharacters is not null)
        {
            foreach (var escapedCharacter in EscapedCharacters)
            {
                if (unescapedCharacters.Contains(escapedCharacter.Key[0]))
                {
                    continue;
                }

                buffer.Replace(escapedCharacter.Key, escapedCharacter.Value);
            }
        }

        if (!ignoreCarrier)
        {
            buffer.Replace("\n", "&#10;");
        }

        return buffer.ToString();
    }

    /// <summary>
    /// Tells whether the character is whitespace that XML and XAML collapse: a space, a tab or
    /// a line break. Other white space, such as a no-break space, is text.
    /// </summary>
    /// <param name="value">The character.</param>
    /// <returns><see langword="true"/> for a space, a tab, a carriage return or a line feed.</returns>
    public static bool IsXmlWhitespace(this char value)
        => value is ' ' or '\t' or '\r' or '\n';

    /// <summary>
    /// Removes the spaces, tabs and line breaks at the start and end of the text, and keeps
    /// other white space, such as a no-break space, which is text.
    /// </summary>
    /// <param name="value">The text.</param>
    /// <returns>The text without the whitespace XML collapses at its ends.</returns>
    public static string TrimXmlWhitespace(this string value)
        => value.Trim(' ', '\t', '\r', '\n');

    public static IEnumerable<string> GetLines(this string source)
    {
        using var reader = new StringReader(source);
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            yield return line;
        }
    }

    public static IList<string> ToList(this string source)
        => !string.IsNullOrEmpty(source)
            ? source.Split(',')
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim())
                .ToList()
            : new List<string>();

    public static IList<NameSelector> ToNameSelectorList(this string source)
        => !string.IsNullOrEmpty(source)
            ? source.Split(',')
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => new NameSelector(s.Trim()))
                .ToList()
            : new List<NameSelector>();

    /// <summary>
    /// Replaces all occurrences of a string with another string (ordinal comparison).
    /// Works on both netstandard2.0 and net10.0.
    /// </summary>
    /// <param name="source">The source string.</param>
    /// <param name="oldValue">The string to find.</param>
    /// <param name="newValue">The replacement string.</param>
    /// <returns>The string with replacements applied.</returns>
    [SuppressMessage("Performance", "CA1307:Specify StringComparison for clarity", Justification = "Cross-target helper; Replace(string, string, StringComparison) not available on netstandard2.0.")]
    internal static string ReplaceOrdinal(
        this string source,
        string oldValue,
        string newValue) =>
        source.Replace(oldValue, newValue);

    /// <summary>
    /// Checks if a string contains the specified character using ordinal comparison.
    /// Works on both netstandard2.0 and net10.0.
    /// </summary>
    /// <param name="source">The source string.</param>
    /// <param name="value">The character to find.</param>
    /// <returns>True if the character was found.</returns>
    [SuppressMessage("Performance", "CA1307:Specify StringComparison for clarity", Justification = "Cross-target helper; char overload with StringComparison not available on netstandard2.0.")]
    [SuppressMessage("Globalization", "CA2249:Consider using String.Contains instead of String.IndexOf", Justification = "Cross-target helper; Contains(char, StringComparison) not available on netstandard2.0.")]
    internal static bool ContainsOrdinal(
        this string source,
        char value) =>
        source.IndexOf(value) >= 0;

    /// <summary>
    /// Checks if a string contains the specified substring using ordinal comparison.
    /// Works on both netstandard2.0 and net10.0.
    /// </summary>
    /// <param name="source">The source string.</param>
    /// <param name="value">The substring to find.</param>
    /// <returns>True if the substring was found.</returns>
    [SuppressMessage("Globalization", "CA2249:Consider using String.Contains instead of String.IndexOf", Justification = "Cross-target helper; Contains(string, StringComparison) not available on netstandard2.0.")]
    internal static bool ContainsOrdinal(
        this string source,
        string value) =>
        source.IndexOf(value, StringComparison.Ordinal) >= 0;

    /// <summary>
    /// Checks if a string contains the specified substring, ignoring case (ordinal comparison).
    /// Works on both netstandard2.0 and net10.0.
    /// </summary>
    /// <param name="source">The source string.</param>
    /// <param name="value">The substring to find.</param>
    /// <returns>True if the substring was found.</returns>
    [SuppressMessage("Globalization", "CA2249:Consider using String.Contains instead of String.IndexOf", Justification = "Cross-target helper; Contains(string, StringComparison) not available on netstandard2.0.")]
    internal static bool ContainsOrdinalIgnoreCase(
        this string source,
        string value) =>
        source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
}