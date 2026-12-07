namespace Atc.XamlToolkit.XamlStyler.Processing;

/// <summary>
/// The <c>.editorconfig</c> properties that apply to one file, after every matching section of
/// every <c>.editorconfig</c> from the file's folder up to the first <c>root = true</c> file.
/// </summary>
public sealed class EditorConfigProperties
{
    /// <summary>
    /// An instance without any properties.
    /// </summary>
    public static readonly EditorConfigProperties Empty = new(
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase),
        Array.Empty<string>());

    internal EditorConfigProperties(
        IReadOnlyDictionary<string, string> values,
        IReadOnlyList<string> sourceFiles)
    {
        Values = values;
        SourceFiles = sourceFiles;
    }

    /// <summary>
    /// Gets every property that applies, by lower-case name, with lower-case values.
    /// </summary>
    public IReadOnlyDictionary<string, string> Values { get; }

    /// <summary>
    /// Gets the <c>.editorconfig</c> files that were read, nearest to the file last.
    /// </summary>
    public IReadOnlyList<string> SourceFiles { get; }

    /// <summary>
    /// Gets <c>indent_style</c> (<c>space</c> or <c>tab</c>), or <see langword="null"/>.
    /// </summary>
    public string? IndentStyle => Get("indent_style");

    /// <summary>
    /// Gets <c>indent_size</c>; when it is <c>tab</c>, the value of <c>tab_width</c>.
    /// </summary>
    public int? IndentSize
    {
        get
        {
            var value = Get("indent_size");
            return string.Equals(value, "tab", StringComparison.Ordinal)
                ? TabWidth
                : ParsePositiveInt(value);
        }
    }

    /// <summary>
    /// Gets <c>tab_width</c>, or <see langword="null"/>.
    /// </summary>
    public int? TabWidth => ParsePositiveInt(Get("tab_width"));

    /// <summary>
    /// Gets <c>charset</c> (for example <c>utf-8</c> or <c>utf-8-bom</c>), or <see langword="null"/>.
    /// </summary>
    public string? Charset => Get("charset");

    /// <summary>
    /// Gets <c>end_of_line</c> (<c>lf</c>, <c>crlf</c> or <c>cr</c>), or <see langword="null"/>.
    /// </summary>
    public string? EndOfLine => Get("end_of_line");

    /// <summary>
    /// Gets <c>insert_final_newline</c>, or <see langword="null"/> when it is not set.
    /// </summary>
    public bool? InsertFinalNewline
        => Get("insert_final_newline") switch
        {
            "true" => true,
            "false" => false,
            _ => null,
        };

    private string? Get(string name)
        => Values.TryGetValue(name, out var value) ? value : null;

    private static int? ParsePositiveInt(string? value)
        => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) && number > 0
            ? number
            : null;
}