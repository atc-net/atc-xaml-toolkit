namespace Atc.XamlToolkit.WinUISample.SourceGeneratorTesting.ShadowedNames;

/// <summary>
/// A control in a namespace with types named like the ones its generated code uses.
/// </summary>
public sealed partial class ShadowedNamesControl : global::Microsoft.UI.Xaml.Controls.UserControl
{
    [DependencyProperty(PropertyChangedCallback = nameof(OnLevelChanged))]
    private int level;

    [DependencyProperty]
    private bool isActive;

    /// <summary>
    /// Without a default value, the default is a member of the property type.
    /// </summary>
    [DependencyProperty]
    private global::Microsoft.UI.Xaml.Controls.Orientation direction;

    [DependencyProperty(GeneratePartialHooks = true)]
    private int count;

    /// <summary>
    /// The default value is written as a new FontFamily.
    /// </summary>
    [DependencyProperty(DefaultValue = "Consolas")]
    private global::Microsoft.UI.Xaml.Media.FontFamily? codeFont;

    /// <summary>
    /// The default values are members of Colors and FontWeights, which on WinUI are not in
    /// the namespaces of Color and FontWeight, and of the FontStyle and FontStretch enums.
    /// </summary>
    [DependencyProperty(GeneratePartialHooks = true)]
    private global::Windows.UI.Color tint;

    [DependencyProperty(DefaultValue = "Red")]
    private global::Windows.UI.Color warningColor;

    [DependencyProperty(DefaultValue = "Red")]
    private global::Microsoft.UI.Xaml.Media.Brush? warningBrush;

    [DependencyProperty]
    private global::Windows.UI.Text.FontWeight weight;

    [DependencyProperty]
    private global::Windows.UI.Text.FontStyle style;

    [DependencyProperty]
    private global::Windows.UI.Text.FontStretch stretch;

    /// <summary>
    /// Partial properties: the generator writes their implementations.
    /// </summary>
    [DependencyProperty(DefaultValue = "Untitled")]
    public partial string Caption { get; set; }

    [DependencyProperty]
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
        global::Microsoft.UI.Xaml.DependencyObject d,
        global::Microsoft.UI.Xaml.DependencyPropertyChangedEventArgs e)
    {
        if (d is ShadowedNamesControl control)
        {
            control.Count = (int)e.NewValue;
        }
    }
}