namespace Atc.XamlToolkit.XamlStyler.Processing;

/// <summary>
/// The outcome of formatting one XAML document.
/// </summary>
public enum XamlFormatStatus
{
    /// <summary>
    /// The document is already formatted.
    /// </summary>
    Unchanged,

    /// <summary>
    /// The document needs formatting (or was formatted, when writing).
    /// </summary>
    Changed,

    /// <summary>
    /// The document could not be formatted; nothing was written.
    /// </summary>
    Error,
}