namespace Atc.XamlToolkit.AvaloniaSample.SampleControls.ValueConverters;

/// <summary>
/// Interaction logic for ValueConverterView.axaml
/// Demonstrates all value converters available in Atc.XamlToolkit.Avalonia
/// organized by category (BoolTo, StringTo, NullTo).
/// </summary>
public partial class ValueConverterView : UserControl
{
    public static readonly StyledProperty<int?> NumberProperty =
        AvaloniaProperty.Register<ValueConverterView, int?>(nameof(Number), 42);

    public ValueConverterView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Gets or sets the number of the NullableIntToStringValueConverter example.
    /// </summary>
    public int? Number
    {
        get => GetValue(NumberProperty);
        set => SetValue(NumberProperty, value);
    }
}