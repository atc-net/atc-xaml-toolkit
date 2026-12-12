namespace Atc.XamlToolkit.WpfSample.SampleControls.ValueConverters;

/// <summary>
/// Interaction logic for ValueConverterView.xaml
/// Demonstrates all value converters available in Atc.XamlToolkit.Wpf
/// organized by category (BoolTo, StringTo, NullTo).
/// </summary>
public partial class ValueConverterView
{
    public static readonly DependencyProperty NumberProperty = DependencyProperty.Register(
        nameof(Number),
        typeof(int?),
        typeof(ValueConverterView),
        new PropertyMetadata(42));

    public ValueConverterView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Gets or sets the number of the NullableIntToStringValueConverter example.
    /// </summary>
    public int? Number
    {
        get => (int?)GetValue(NumberProperty);
        set => SetValue(NumberProperty, value);
    }
}