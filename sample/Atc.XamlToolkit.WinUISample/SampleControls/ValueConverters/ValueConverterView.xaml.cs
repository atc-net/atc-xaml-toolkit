namespace Atc.XamlToolkit.WinUISample.SampleControls.ValueConverters;

/// <summary>
/// Interaction logic for ValueConverterView.xaml
/// Demonstrates all value converters available in Atc.XamlToolkit.WinUI
/// organized by category (BoolTo, StringTo, NullTo).
/// </summary>
public sealed partial class ValueConverterView : INotifyPropertyChanged
{
    private int? number = 42;

    public ValueConverterView()
    {
        InitializeComponent();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Gets or sets the number of the NullableIntToStringValueConverter example.
    /// </summary>
    public int? Number
    {
        get => number;
        set
        {
            if (number == value)
            {
                return;
            }

            number = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Number)));
        }
    }
}