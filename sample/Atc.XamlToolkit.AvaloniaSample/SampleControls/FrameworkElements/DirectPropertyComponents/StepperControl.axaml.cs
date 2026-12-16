namespace Atc.XamlToolkit.AvaloniaSample.SampleControls.FrameworkElements.DirectPropertyComponents;

/// <summary>
/// Example custom control using [DirectProperty] attributes.
/// A direct property keeps its value in a field of the control instead of the property system's value store, and its
/// generated setter raises the change with SetAndRaise. It can be bound, but not styled or animated.
/// </summary>
public partial class StepperControl : UserControl
{
    public StepperControl()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Gets or sets the value. The field keeps it, so code sets the property, not the field (AtcXamlToolkit0033);
    /// ClearValue(ValueProperty) sets the UnsetValue.
    /// </summary>
    [DirectProperty(UnsetValue = 0, DefaultBindingMode = Avalonia.Data.BindingMode.TwoWay, GeneratePartialHooks = true)]
    private int value;

    /// <summary>
    /// Gets or sets the largest value, from a partial property (C# 14): the value is kept in its backing field, which
    /// the initializer sets.
    /// </summary>
    [DirectProperty(GeneratePartialHooks = true)]
    public partial int Maximum { get; set; } = 10;

    /// <summary>
    /// Gets a value indicating whether the value is the largest. It is read-only: registered without a setter, so
    /// bindings and SetValue cannot set it; the control sets it.
    /// </summary>
    [DirectProperty(IsReadOnly = true)]
    public partial bool IsAtMaximum { get; private set; }

    partial void OnValueChanged(
        int oldValue,
        int newValue)
        => IsAtMaximum = newValue >= Maximum;

    partial void OnMaximumChanged(
        int oldValue,
        int newValue)
        => IsAtMaximum = Value >= newValue;

    [RelayCommand]
    private void Decrement()
        => Value = System.Math.Max(0, Value - 1);

    [RelayCommand]
    private void Increment()
        => Value = System.Math.Min(Maximum, Value + 1);

    [RelayCommand]
    private void Reset()
        => ClearValue(ValueProperty);
}