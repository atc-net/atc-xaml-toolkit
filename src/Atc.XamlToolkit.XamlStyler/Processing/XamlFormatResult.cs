namespace Atc.XamlToolkit.XamlStyler.Processing;

/// <summary>
/// The result of checking or formatting one XAML document.
/// </summary>
public sealed class XamlFormatResult
{
    internal XamlFormatResult(
        string? filePath,
        XamlFormatStatus status,
        string originalText)
    {
        FilePath = filePath;
        Status = status;
        OriginalText = originalText;
    }

    /// <summary>
    /// Gets the file, or <see langword="null"/> for text.
    /// </summary>
    public string? FilePath { get; }

    /// <summary>
    /// Gets the outcome.
    /// </summary>
    public XamlFormatStatus Status { get; }

    /// <summary>
    /// Gets a value indicating whether the file was written.
    /// </summary>
    public bool Written { get; internal set; }

    /// <summary>
    /// Gets the text before formatting.
    /// </summary>
    public string OriginalText { get; }

    /// <summary>
    /// Gets the formatted text, or <see langword="null"/> when <see cref="Status"/> is
    /// <see cref="XamlFormatStatus.Error"/>.
    /// </summary>
    public string? FormattedText { get; internal init; }

    /// <summary>
    /// Gets why the document could not be formatted.
    /// </summary>
    public string? ErrorMessage { get; internal init; }

    /// <summary>
    /// Gets the line of a XAML syntax error (1-based), when known.
    /// </summary>
    public int? ErrorLine { get; internal init; }

    /// <summary>
    /// Gets the column of a XAML syntax error (1-based), when known.
    /// </summary>
    public int? ErrorColumn { get; internal init; }

    /// <summary>
    /// Gets notes that did not stop the formatting.
    /// </summary>
    public IReadOnlyList<string> Warnings { get; internal init; } = Array.Empty<string>();

    /// <summary>
    /// Gets the settings that were used, when they were resolved for a file.
    /// </summary>
    public XamlStylerSettings? Settings { get; internal init; }
}