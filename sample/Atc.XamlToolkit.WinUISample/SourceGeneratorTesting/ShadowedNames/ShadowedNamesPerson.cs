namespace Atc.XamlToolkit.WinUISample.SourceGeneratorTesting.ShadowedNames;

/// <summary>
/// A DTO wrapped by <see cref="ShadowedNamesPersonViewModel"/>.
/// </summary>
public sealed class ShadowedNamesPerson
{
    public string Name { get; set; } = string.Empty;

    public global::Microsoft.UI.Xaml.Controls.Orientation Direction { get; set; }

    public global::System.Collections.Generic.IList<string> Tags { get; set; } = [];
}