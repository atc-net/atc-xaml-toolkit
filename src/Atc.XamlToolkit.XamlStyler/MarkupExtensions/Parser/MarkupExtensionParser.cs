#pragma warning disable MA0051 // Method is too long
namespace Atc.XamlToolkit.XamlStyler.MarkupExtensions.Parser;

/// <summary>
/// Hand-written recursive descent parser for XAML markup extensions.
/// Replaces the Irony-based parser from the upstream Xavalon/XamlStyler project.
/// </summary>
internal sealed class MarkupExtensionParser
{
    /// <summary>
    /// Attempts to parse a markup extension string into a <see cref="MarkupExtension"/> graph.
    /// </summary>
    /// <param name="sourceText">The markup extension string (e.g., "{Binding Path=Name}").</param>
    /// <param name="graph">The parsed result, or null if parsing failed.</param>
    /// <returns>True if parsing succeeded.</returns>
    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Parser must not throw; returns false on any failure.")]
    public static bool TryParse(
        string sourceText,
        out MarkupExtension? graph)
    {
        graph = null;

        try
        {
            var reader = new TokenReader(sourceText);
            graph = ParseMarkupExtension(reader);

            // Anything left after the closing brace means the value is not a single markup
            // extension (e.g. "{0} of {1}"); treating it as one would discard the remainder.
            reader.SkipWhitespace();

            if (!reader.IsAtEnd)
            {
                graph = null;
            }

            return graph is not null;
        }
        catch
        {
            return false;
        }
    }

    private static MarkupExtension? ParseMarkupExtension(TokenReader reader)
    {
        reader.SkipWhitespace();

        if (!reader.TryConsume('{'))
        {
            return null;
        }

        reader.SkipWhitespace();

        // Read type name (everything up to whitespace, '}', or end)
        var typeName = reader.ReadTypeName();
        if (string.IsNullOrEmpty(typeName))
        {
            return null;
        }

        reader.SkipWhitespace();

        // If immediately closed, it's a parameterless extension
        if (reader.TryConsume('}'))
        {
            return new MarkupExtension(typeName);
        }

        // Parse arguments
        var arguments = new List<Argument>();
        var isFirst = true;

        while (!reader.IsAtEnd)
        {
            reader.SkipWhitespace();

            if (reader.TryConsume('}'))
            {
                return new MarkupExtension(typeName, arguments.ToArray());
            }

            if (!isFirst)
            {
                if (!reader.TryConsume(','))
                {
                    return null;
                }

                reader.SkipWhitespace();
            }

            isFirst = false;

            var argument = ParseArgument(reader);
            if (argument is null)
            {
                return null;
            }

            arguments.Add(argument);
        }

        return null;
    }

    private static Argument? ParseArgument(TokenReader reader)
    {
        reader.SkipWhitespace();

        // Check for nested markup extension
        if (reader.Peek() == '{')
        {
            var nested = ParseMarkupExtension(reader);
            return nested is not null ? new PositionalArgument(nested) : null;
        }

        // Read a token -- could be a member name (if followed by '=') or a positional value
        var token = reader.ReadValueToken();
        if (token is null)
        {
            return null;
        }

        reader.SkipWhitespace();

        // If followed by '=', this is a named argument
        if (reader.TryConsume('='))
        {
            reader.SkipWhitespace();

            Value? value;

            if (reader.Peek() == '{')
            {
                var nested = ParseMarkupExtension(reader);
                if (nested is null)
                {
                    return null;
                }

                value = nested;
            }
            else
            {
                var valueToken = reader.ReadValueToken();
                if (valueToken is null)
                {
                    return null;
                }

                value = new LiteralValue(valueToken);
            }

            return new NamedArgument(token, value);
        }

        return new PositionalArgument(new LiteralValue(token));
    }

    /// <summary>
    /// Simple character-by-character reader for tokenizing markup extension strings.
    /// </summary>
    private sealed class TokenReader
    {
        /// <summary>
        /// A quote written as an XML entity reaches the parser in the masked form the
        /// XmlEscapingService gives entities before the document is parsed.
        /// </summary>
        private static readonly string[] MaskedQuotes = ["__amp__quot__scln__", "__amp__apos__scln__"];

        private readonly string source;
        private int position;

        public TokenReader(string source)
        {
            this.source = source;
        }

        public bool IsAtEnd => position >= source.Length;

        public char Peek() => IsAtEnd ? '\0' : source[position];

        /// <summary>
        /// Only the whitespace XAML skips: a no-break space is part of a value.
        /// </summary>
        public void SkipWhitespace()
        {
            while (!IsAtEnd && source[position].IsXmlWhitespace())
            {
                position++;
            }
        }

        public bool TryConsume(char expected)
        {
            if (IsAtEnd || source[position] != expected)
            {
                return false;
            }

            position++;
            return true;
        }

        public string ReadTypeName()
        {
            var start = position;

            while (!IsAtEnd)
            {
                var c = source[position];
                if (c == ' ' || c == '}' || c == '{' || c == '\r' || c == '\n' || c == '\t')
                {
                    break;
                }

                position++;
            }

            return source.Substring(start, position - start);
        }

        /// <summary>
        /// Reads a value token: either a quoted string or an unquoted value
        /// terminated by ',', '}', or '=' (for unquoted tokens).
        /// </summary>
        /// <returns>The token value, or null if at end.</returns>
        public string? ReadValueToken()
        {
            if (IsAtEnd)
            {
                return null;
            }

            var c = source[position];

            // Quoted string
            if (c == '\'' || c == '"')
            {
                return ReadQuotedString(c);
            }

            // Quoted string whose quotes are written as XML entities (&quot; / &apos;)
            foreach (var maskedQuote in MaskedQuotes)
            {
                if (string.CompareOrdinal(source, position, maskedQuote, 0, maskedQuote.Length) == 0)
                {
                    return ReadMaskedQuotedString(maskedQuote) ?? ReadUnquotedValue();
                }
            }

            // Escaped literal: {} prefix means literal text
            if (c == '{' && position + 1 < source.Length && source[position + 1] == '}')
            {
                position += 2;
                return ReadUnquotedValue();
            }

            return ReadUnquotedValue();
        }

        private string? ReadMaskedQuotedString(string maskedQuote)
        {
            var closingQuoteStart = source.IndexOf(maskedQuote, position + maskedQuote.Length, StringComparison.Ordinal);
            if (closingQuoteStart < 0)
            {
                // Unterminated - not a quoted string after all.
                return null;
            }

            // The value is written back verbatim, including the quotes.
            var start = position;
            position = closingQuoteStart + maskedQuote.Length;
            return source.Substring(start, position - start);
        }

        private string ReadQuotedString(char quote)
        {
            position++; // skip opening quote
            var sb = new StringBuilder();
            sb.Append(quote); // preserve opening quote

            while (!IsAtEnd)
            {
                var c = source[position];
                if (c == quote)
                {
                    position++; // skip closing quote
                    sb.Append(quote); // preserve closing quote
                    return sb.ToString();
                }

                if (c == '\\')
                {
                    // Keep the escape character: the value is written back verbatim.
                    sb.Append(c);
                    position++;

                    if (!IsAtEnd)
                    {
                        sb.Append(source[position]);
                        position++;
                    }

                    continue;
                }

                sb.Append(c);
                position++;
            }

            sb.Append(quote); // unterminated - still preserve
            return sb.ToString();
        }

        private string ReadUnquotedValue()
        {
            var start = position;
            var braceDepth = 0;
            var lastNonWhitespace = position;

            while (!IsAtEnd)
            {
                var c = source[position];

                switch (c)
                {
                    case '{':
                        braceDepth++;
                        position++;
                        lastNonWhitespace = position;
                        continue;

                    case '}':
                        if (braceDepth > 0)
                        {
                            braceDepth--;
                            position++;
                            lastNonWhitespace = position;
                            continue;
                        }

                        // End of value (closing brace of parent extension)
                        return TrimResult(start, lastNonWhitespace);

                    case ',' or '=':
                        if (braceDepth == 0)
                        {
                            return TrimResult(start, lastNonWhitespace);
                        }

                        position++;
                        lastNonWhitespace = position;
                        continue;

                    case '\\':
                        position++; // skip escape char

                        if (!IsAtEnd)
                        {
                            position++;
                            lastNonWhitespace = position;
                        }

                        continue;

                    default:
                        position++;

                        if (!c.IsXmlWhitespace())
                        {
                            lastNonWhitespace = position;
                        }

                        continue;
                }
            }

            return TrimResult(start, lastNonWhitespace);
        }

        private string TrimResult(
            int start,
            int lastNonWhitespace)
        {
            var length = lastNonWhitespace - start;
            return length > 0 ? source.Substring(start, length) : string.Empty;
        }
    }
}