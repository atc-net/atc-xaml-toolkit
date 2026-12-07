namespace Atc.XamlToolkit.XamlStyler.Processing;

/// <summary>
/// Controls how <see cref="XamlStylerSettingsResolver"/> finds the settings for a file.
/// </summary>
public sealed class XamlStylerResolverOptions
{
    /// <summary>
    /// Gets or sets a configuration file to use for every file. When set, no
    /// <c>Settings.XamlStyler</c> is searched for.
    /// </summary>
    public string? ConfigFilePath { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the search for <c>Settings.XamlStyler</c> goes
    /// past the solution or repository folder, up to the drive root. Default <see langword="false"/>,
    /// which matches the Visual Studio extension's default.
    /// </summary>
    public bool SearchToDriveRoot { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether <c>.editorconfig</c> is read for indentation,
    /// charset, line endings and the final newline. Default <see langword="true"/>.
    /// </summary>
    public bool UseEditorConfig { get; set; } = true;

    /// <summary>
    /// Gets or sets a callback that changes the options last, after the configuration file and
    /// <c>.editorconfig</c>; command-line overrides go here.
    /// </summary>
    public Action<XamlStylerOptions>? ConfigureOptions { get; set; }
}