namespace Atc.XamlToolkit.XamlStyler.Processing;

/// <summary>
/// Everything that decides how one XAML file is formatted: the styler options and how the
/// file is written. Created by <see cref="XamlStylerSettingsResolver"/>, or directly.
/// </summary>
public sealed class XamlStylerSettings
{
    private static readonly IReadOnlyDictionary<string, string> NoSources =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Initializes a new instance of the <see cref="XamlStylerSettings"/> class.
    /// </summary>
    /// <param name="options">The styler options.</param>
    public XamlStylerSettings(XamlStylerOptions options)
    {
        Options = options ?? throw new ArgumentNullException(nameof(options));
    }

    /// <summary>
    /// Gets the styler options. <see cref="XamlStylerOptions.LineEnding"/> set to
    /// <see cref="LineEnding.Auto"/> keeps the line endings the document already uses.
    /// </summary>
    public XamlStylerOptions Options { get; }

    /// <summary>
    /// Gets the <c>Settings.XamlStyler</c> file the options came from, or <see langword="null"/>.
    /// </summary>
    public string? ConfigFilePath { get; init; }

    /// <summary>
    /// Gets why the settings could not be read (a <c>Settings.XamlStyler</c> or
    /// <c>.editorconfig</c> file, or the search for them), or <see langword="null"/>. Files are not
    /// formatted while it is set.
    /// </summary>
    public string? ConfigFileError { get; init; }

    /// <summary>
    /// Gets notes on the <c>Settings.XamlStyler</c> file that did not stop the formatting: keys that are not a
    /// setting, which are ignored, and settings written with the name of their C# property, such as
    /// <c>ThicknessStyle</c> for <c>ThicknessSeparator</c>, which are used. Empty when there is nothing to note.
    /// </summary>
    /// <remarks>
    /// The notes are about the file, not about one XAML file, so a tool that formats many files reports them
    /// once for each <see cref="ConfigFilePath"/>.
    /// </remarks>
    public IReadOnlyList<string> ConfigFileWarnings { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Gets what happens with the line break at the end of the file.
    /// </summary>
    public FinalNewlineHandling FinalNewline { get; init; } = FinalNewlineHandling.Preserve;

    /// <summary>
    /// Gets how the file's byte order mark is written.
    /// </summary>
    public XamlEncodingHandling Encoding { get; init; } = XamlEncodingHandling.Preserve;

    /// <summary>
    /// Gets the <c>.editorconfig</c> properties that were read.
    /// </summary>
    public EditorConfigProperties EditorConfig { get; init; } = EditorConfigProperties.Empty;

    /// <summary>
    /// Gets where each setting came from, by its <c>Settings.XamlStyler</c> name (plus
    /// <c>LineEnding</c>, <c>FinalNewline</c> and <c>Encoding</c>): <c>default</c>,
    /// <c>Settings.XamlStyler (path)</c>, <c>.editorconfig (path)</c> or <c>override</c>.
    /// </summary>
    public IReadOnlyDictionary<string, string> Sources { get; init; } = NoSources;
}