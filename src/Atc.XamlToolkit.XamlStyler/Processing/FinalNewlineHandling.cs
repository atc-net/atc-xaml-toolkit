namespace Atc.XamlToolkit.XamlStyler.Processing;

/// <summary>
/// What happens with the line break at the end of a formatted file.
/// </summary>
public enum FinalNewlineHandling
{
    /// <summary>
    /// End with a line break when the original ended with one (no <c>insert_final_newline</c>).
    /// </summary>
    Preserve,

    /// <summary>
    /// Always end with one line break (<c>insert_final_newline = true</c>).
    /// </summary>
    Insert,

    /// <summary>
    /// Never end with a line break (<c>insert_final_newline = false</c>).
    /// </summary>
    Remove,
}