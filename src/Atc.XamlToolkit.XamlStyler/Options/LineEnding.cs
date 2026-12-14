namespace Atc.XamlToolkit.XamlStyler.Options;

/// <summary>
/// The line breaks of a formatted document.
/// </summary>
public enum LineEnding
{
    /// <summary>
    /// Keep the line break the document uses: the one its first line ends with, or <see cref="Environment.NewLine"/>
    /// for a document of one line. A document with both kinds gets the one of its first line.
    /// </summary>
    Preserve,

    /// <summary>LF (<c>\n</c>), as <c>end_of_line = lf</c> in <c>.editorconfig</c>.</summary>
    LF,

    /// <summary>CRLF (<c>\r\n</c>), as <c>end_of_line = crlf</c> in <c>.editorconfig</c>.</summary>
    CRLF,
}