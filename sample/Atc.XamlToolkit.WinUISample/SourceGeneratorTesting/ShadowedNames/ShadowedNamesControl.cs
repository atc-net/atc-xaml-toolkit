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

    // Without a default value, the default is a member of the property type.
    [DependencyProperty]
    private global::Microsoft.UI.Xaml.Controls.Orientation direction;

    [DependencyProperty(GeneratePartialHooks = true)]
    private int count;

    // The default value is written as a new FontFamily.
    [DependencyProperty(DefaultValue = "Consolas")]
    private global::Microsoft.UI.Xaml.Media.FontFamily? codeFont;

    [AttachedProperty]
    private static bool isHighlighted;

    [RelayCommand]
    private void Reset()
        => Level = 0;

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