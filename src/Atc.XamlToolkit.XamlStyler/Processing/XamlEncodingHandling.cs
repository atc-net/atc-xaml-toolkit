namespace Atc.XamlToolkit.XamlStyler.Processing;

/// <summary>
/// How a formatted UTF-8 file is written.
/// </summary>
public enum XamlEncodingHandling
{
    /// <summary>
    /// Keep the byte order mark as it is (no <c>charset</c> in <c>.editorconfig</c>).
    /// </summary>
    Preserve,

    /// <summary>
    /// UTF-8 without a byte order mark (<c>charset = utf-8</c>).
    /// </summary>
    Utf8,

    /// <summary>
    /// UTF-8 with a byte order mark (<c>charset = utf-8-bom</c>).
    /// </summary>
    Utf8Bom,
}