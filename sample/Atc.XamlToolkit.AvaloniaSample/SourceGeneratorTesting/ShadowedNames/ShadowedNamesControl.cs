namespace Atc.XamlToolkit.AvaloniaSample.SourceGeneratorTesting.ShadowedNames;

/// <summary>
/// A control in a namespace with types named like the ones its generated code uses.
/// </summary>
public sealed partial class ShadowedNamesControl : global::Avalonia.Controls.UserControl
{
    [StyledProperty(PropertyChangedCallback = nameof(OnLevelChanged))]
    private int level;

    [StyledProperty]
    private bool isActive;

    /// <summary>
    /// Without a default value, the default is a member of the property type.
    /// </summary>
    [StyledProperty]
    private global::Avalonia.Layout.Orientation direction;

    [StyledProperty(GeneratePartialHooks = true)]
    private int count;

    /// <summary>
    /// The default value is written as a new FontFamily.
    /// </summary>
    [StyledProperty(DefaultValue = "Consolas")]
    private global::Avalonia.Media.FontFamily? codeFont;

    /// <summary>
    /// Partial properties: the generator writes their implementations.
    /// </summary>
    [StyledProperty(DefaultValue = "Untitled")]
    public partial string Caption { get; set; }

    [StyledProperty]
    public partial bool IsEdited { get; private set; }

    [AttachedProperty]
    private static bool isHighlighted;

    [RelayCommand]
    private void Reset()
    {
        Level = 0;
        IsEdited = false;
    }

    private static void OnLevelChanged(
        global::Avalonia.AvaloniaObject d,
        global::Avalonia.AvaloniaPropertyChangedEventArgs e)
    {
        if (d is ShadowedNamesControl control)
        {
            control.Count = e.GetNewValue<int>();
        }
    }
}