namespace Atc.XamlToolkit.XamlStyler.DocumentManipulation;

/// <summary>
/// Represents a DOS-style wildcard pattern: <c>*</c> matches any run of characters, <c>?</c> any one character.
/// </summary>
/// <remarks>
/// A pattern without wildcards is compared as a string, and <c>*</c> matches everything without a regex. Only a
/// pattern with wildcards gets one, interpreted rather than compiled: a service has dozens of patterns, and
/// compiling each costs far more than the few matches it is used for.
/// </remarks>
internal sealed class Wildcard
{
    private readonly string pattern;
    private readonly Regex? regex;
    private readonly bool matchesEverything;

    public Wildcard(string pattern)
    {
        this.pattern = pattern;
        matchesEverything = string.Equals(pattern, "*", StringComparison.Ordinal);

        if (!matchesEverything && pattern.IndexOfAny(['*', '?']) >= 0)
        {
            regex = new Regex(WildcardToRegex(pattern), RegexOptions.None, TimeSpan.FromSeconds(5));
        }
    }

    public bool IsMatch(string input)
        => matchesEverything ||
           (regex?.IsMatch(input) ?? string.Equals(input, pattern, StringComparison.Ordinal));

    public override string ToString()
        => pattern;

    private static string WildcardToRegex(string pattern) =>
        "^" + Regex.Escape(pattern).ReplaceOrdinal("\\*", ".*").ReplaceOrdinal("\\?", ".") + "$";
}