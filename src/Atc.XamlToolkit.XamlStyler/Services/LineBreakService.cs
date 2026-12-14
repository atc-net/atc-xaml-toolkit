namespace Atc.XamlToolkit.XamlStyler.Services;

/// <summary>
/// The line break of a formatted document, shared by <see cref="XamlStylerService"/> and
/// <see cref="Processing.XamlFileFormatter"/> so both give <see cref="LineEnding"/> the same meaning.
/// </summary>
internal static class LineBreakService
{
    /// <summary>
    /// Returns the line break to write: the one <paramref name="lineEnding"/> names, or for
    /// <see cref="LineEnding.Preserve"/> the one the first line of <paramref name="original"/> ends with
    /// (<see cref="Environment.NewLine"/> when it has a single line).
    /// </summary>
    /// <param name="original">The document before formatting.</param>
    /// <param name="lineEnding">The line ending of the options.</param>
    /// <returns><c>"\n"</c> or <c>"\r\n"</c>.</returns>
    public static string Choose(
        string original,
        LineEnding lineEnding)
    {
        switch (lineEnding)
        {
            case LineEnding.LF:
                return "\n";
            case LineEnding.CRLF:
                return "\r\n";
        }

        var firstLineFeed = original.IndexOf("\n", StringComparison.Ordinal);
        if (firstLineFeed < 0)
        {
            return Environment.NewLine;
        }

        return firstLineFeed > 0 && original[firstLineFeed - 1] == '\r'
            ? "\r\n"
            : "\n";
    }

    /// <summary>
    /// Writes every line break of <paramref name="text"/> as <paramref name="lineBreak"/>.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="lineBreak"><c>"\n"</c> or <c>"\r\n"</c>.</param>
    /// <returns>The text with one kind of line break.</returns>
    public static string Normalize(
        string text,
        string lineBreak)
    {
        var normalized = text.ReplaceOrdinal("\r\n", "\n");
        return string.Equals(lineBreak, "\n", StringComparison.Ordinal)
            ? normalized
            : normalized.ReplaceOrdinal("\n", lineBreak);
    }
}