namespace Atc.XamlToolkit.Tests.XUnitTestTypes;

/// <summary>An observable object whose type descriptor lists a property that has no CLR property.</summary>
internal sealed class DescriptorObservableObject : ObservableObject, ICustomTypeDescriptor
{
    private readonly bool hasDynamic;

    public DescriptorObservableObject(bool hasDynamic)
        => this.hasDynamic = hasDynamic;

    public AttributeCollection GetAttributes()
        => TypeDescriptor.GetAttributes(this, noCustomTypeDesc: true);

    public string? GetClassName()
        => TypeDescriptor.GetClassName(this, noCustomTypeDesc: true);

    public string? GetComponentName()
        => TypeDescriptor.GetComponentName(this, noCustomTypeDesc: true);

    public TypeConverter GetConverter()
        => TypeDescriptor.GetConverter(this, noCustomTypeDesc: true);

    public EventDescriptor? GetDefaultEvent()
        => TypeDescriptor.GetDefaultEvent(this, noCustomTypeDesc: true);

    public PropertyDescriptor? GetDefaultProperty()
        => TypeDescriptor.GetDefaultProperty(this, noCustomTypeDesc: true);

    public object? GetEditor(Type editorBaseType)
        => TypeDescriptor.GetEditor(this, editorBaseType, noCustomTypeDesc: true);

    public EventDescriptorCollection GetEvents()
        => TypeDescriptor.GetEvents(this, noCustomTypeDesc: true);

    public EventDescriptorCollection GetEvents(Attribute[]? attributes)
        => TypeDescriptor.GetEvents(this, attributes, noCustomTypeDesc: true);

    public PropertyDescriptorCollection GetProperties()
        => GetProperties(attributes: null);

    public PropertyDescriptorCollection GetProperties(Attribute[]? attributes)
    {
        var properties = TypeDescriptor
            .GetProperties(this, attributes, noCustomTypeDesc: true)
            .Cast<PropertyDescriptor>()
            .ToList();

        if (hasDynamic)
        {
            properties.Add(new DynamicPropertyDescriptor());
        }

        return new PropertyDescriptorCollection(properties.ToArray());
    }

    public object GetPropertyOwner(PropertyDescriptor? pd)
        => this;
}