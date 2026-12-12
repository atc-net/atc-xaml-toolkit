namespace Atc.XamlToolkit.Tests.XUnitTestTypes;

internal sealed class DynamicPropertyDescriptor : PropertyDescriptor
{
    public DynamicPropertyDescriptor()
        : base("Dynamic", attrs: null)
    {
    }

    public override Type ComponentType => typeof(DescriptorObservableObject);

    public override bool IsReadOnly => true;

    public override Type PropertyType => typeof(int);

    public override bool CanResetValue(object component)
        => false;

    public override object? GetValue(object? component)
        => 0;

    public override void ResetValue(object component)
    {
    }

    public override void SetValue(
        object? component,
        object? value)
    {
    }

    public override bool ShouldSerializeValue(object component)
        => false;
}