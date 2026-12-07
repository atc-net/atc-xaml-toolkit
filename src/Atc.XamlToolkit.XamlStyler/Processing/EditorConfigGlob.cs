namespace Atc.XamlToolkit.XamlStyler.Processing;

/// <summary>
/// Turns an <c>.editorconfig</c> section pattern into a regular expression that matches a
/// path relative to the folder of the <c>.editorconfig</c> file, with <c>/</c> as separator
/// and a leading <c>/</c> (for example <c>/Views/MainView.xaml</c>).
/// </summary>
internal static class EditorConfigGlob
{
    private static readonly Regex NumericRange = new(
        @"^-?\d+\.\.-?\d+$",
        RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1));

    /// <summary>
    /// Returns the regular expression, or <see langword="null"/> for an empty pattern.
    /// </summary>
    /// <param name="pattern">The section pattern, without the brackets.</param>
    /// <param name="matchTimeout">The match timeout of the regular expression.</param>
    /// <returns>The regular expression, or <see langword="null"/>.</returns>
    public static Regex? ToRegex(
        string pattern,
        TimeSpan matchTimeout)
    {
        if (string.IsNullOrWhiteSpace(pattern))
        {
            return null;
        }

        // Like the EditorConfig core, which puts the folder of the .editorconfig file in front:
        // a pattern without a slash matches the file name in any folder below it, and one with a
        // slash is relative to that folder. The leading slash lets "**/" at the start match no
        // folder at all, as "/**/" does elsewhere.
        var body = pattern.IndexOf("/", StringComparison.Ordinal) < 0
            ? "/(?:.*/)?" + Convert(pattern)
            : Convert("/" + pattern.TrimStart('/'));

        return new Regex(
            "^" + body + "$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            matchTimeout);
    }

    [SuppressMessage("Major Code Smell", "S127:\"for\" loop stop conditions should be invariant", Justification = "The loop skips the characters a token consumed.")]
    private static string Convert(string pattern)
    {
        var builder = new StringBuilder();

        for (var i = 0; i < pattern.Length; i++)
        {
            var c = pattern[i];
            switch (c)
            {
                case '*' when i + 1 < pattern.Length && pattern[i + 1] == '*':
                    builder.Append(".*");
                    i++;
                    break;
                case '*':
                    builder.Append("[^/]*");
                    break;
                case '?':
                    builder.Append("[^/]");
                    break;
                case '/' when string.CompareOrdinal(pattern, i, "/**/", 0, 4) == 0:
                    builder.Append("(?:/|/.*/)");
                    i += 3;
                    break;
                case '[':
                    i = AppendCharacterClass(pattern, i, builder);
                    break;
                case '{':
                    i = AppendAlternatives(pattern, i, builder);
                    break;
                case '\\' when i + 1 < pattern.Length:
                    builder.Append(Regex.Escape(pattern[i + 1].ToString()));
                    i++;
                    break;
                default:
                    builder.Append(Regex.Escape(c.ToString()));
                    break;
            }
        }

        return builder.ToString();
    }

    private static int AppendCharacterClass(
        string pattern,
        int start,
        StringBuilder builder)
    {
        var end = pattern.IndexOf(']', start + 1);
        if (end < 0)
        {
            builder.Append(@"\[");
            return start;
        }

        var inner = pattern.Substring(start + 1, end - start - 1);
        var negate = inner.Length > 0 && inner[0] == '!';
        if (negate)
        {
            inner = inner.Substring(1);
        }

        builder
            .Append(negate ? "[^" : "[")
            .Append(inner.ReplaceOrdinal(@"\", @"\\").ReplaceOrdinal("[", @"\["))
            .Append(']');

        return end;
    }

    private static int AppendAlternatives(
        string pattern,
        int start,
        StringBuilder builder)
    {
        var end = FindClosingBrace(pattern, start);
        if (end < 0)
        {
            builder.Append(@"\{");
            return start;
        }

        var inner = pattern.Substring(start + 1, end - start - 1);

        if (NumericRange.IsMatch(inner))
        {
            builder.Append(@"-?\d+");
        }
        else if (inner.IndexOf(",", StringComparison.Ordinal) < 0)
        {
            builder.Append(@"\{").Append(Convert(inner)).Append(@"\}");
        }
        else
        {
            builder
                .Append("(?:")
                .Append(string.Join("|", SplitTopLevel(inner).Select(Convert)))
                .Append(')');
        }

        return end;
    }

    private static int FindClosingBrace(
        string pattern,
        int start)
    {
        var depth = 0;

        for (var i = start; i < pattern.Length; i++)
        {
            if (pattern[i] == '{')
            {
                depth++;
            }
            else if (pattern[i] == '}' && --depth == 0)
            {
                return i;
            }
        }

        return -1;
    }

    private static List<string> SplitTopLevel(string inner)
    {
        var parts = new List<string>();
        var depth = 0;
        var partStart = 0;

        for (var i = 0; i < inner.Length; i++)
        {
            switch (inner[i])
            {
                case '{':
                    depth++;
                    break;
                case '}':
                    depth--;
                    break;
                case ',' when depth == 0:
                    parts.Add(inner.Substring(partStart, i - partStart));
                    partStart = i + 1;
                    break;
            }
        }

        parts.Add(inner.Substring(partStart));
        return parts;
    }
}