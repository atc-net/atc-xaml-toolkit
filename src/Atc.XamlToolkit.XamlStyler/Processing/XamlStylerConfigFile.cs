namespace Atc.XamlToolkit.XamlStyler.Processing;

/// <summary>
/// Writes <c>Settings.XamlStyler</c> files.
/// </summary>
public static class XamlStylerConfigFile
{
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>
    /// Returns the JSON text of a <c>Settings.XamlStyler</c> file that holds every setting of
    /// <paramref name="options"/>, under the names the XAML Styler extension for Visual Studio
    /// and its console tool read. Commit it at the solution root, so the extension and command
    /// line tools format alike.
    /// </summary>
    /// <remarks>
    /// An unset <see cref="XamlStylerOptions.IndentWithTabs"/> is written as <see langword="false"/>,
    /// because the extension reads it as a boolean; <paramref name="options"/> is not changed.
    /// </remarks>
    /// <param name="options">The options to write.</param>
    /// <returns>The JSON text.</returns>
    public static string CreateJson(XamlStylerOptions options)
    {
        if (options is null)
        {
            throw new ArgumentNullException(nameof(options));
        }

        var written = options.Clone();
        written.IndentWithTabs ??= false;

        return JsonSerializer.Serialize(written, WriteOptions);
    }
}