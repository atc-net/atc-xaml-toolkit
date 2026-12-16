namespace Atc.XamlToolkit.WpfSample.SourceGeneratorTesting.ShadowedNames;

/// <summary>
/// A control in a namespace with types named like the ones its generated code uses.
/// </summary>
[SuppressMessage("", "SA1311", Justification = "OK.")]
public sealed partial class ShadowedNamesControl : global::System.Windows.Controls.UserControl
{
    [RoutedEvent]
    private static readonly global::System.Windows.RoutedEvent tap;

    [DependencyProperty(PropertyChangedCallback = nameof(OnLevelChanged))]
    private int level;

    [DependencyProperty]
    private bool isActive;

    /// <summary>
    /// Without a default value, the default is a member of the property type.
    /// </summary>
    [DependencyProperty]
    private global::System.Windows.Controls.Orientation direction;

    [DependencyProperty(IsReadOnly = true)]
    private int count;

    [DependencyProperty(GenerateCoerceHook = true, GeneratePartialHooks = true)]
    private double size;

    /// <summary>
    /// The default value is written as a new FontFamily.
    /// </summary>
    [DependencyProperty(DefaultValue = "Consolas")]
    private global::System.Windows.Media.FontFamily? codeFont;

    /// <summary>
    /// FrameworkPropertyMetadata without flags is given FrameworkPropertyMetadataOptions.None.
    /// </summary>
    [DependencyProperty(MetadataType = DependencyPropertyMetadataType.FrameworkPropertyMetadata, DefaultValue = 1)]
    private int step;

    /// <summary>
    /// Partial properties: the generator writes their implementations.
    /// </summary>
    [DependencyProperty(DefaultValue = "Untitled")]
    public partial string Caption { get; set; }

    [DependencyProperty(IsReadOnly = true)]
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
        global::System.Windows.DependencyObject d,
        global::System.Windows.DependencyPropertyChangedEventArgs e)
    {
        if (d is ShadowedNamesControl control)
        {
            control.Count = (int)e.NewValue;
        }
    }

    private partial double CoerceSize(double value)
        => global::System.Math.Max(0, value);
}