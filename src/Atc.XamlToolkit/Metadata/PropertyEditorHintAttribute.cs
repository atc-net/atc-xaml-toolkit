namespace Atc.XamlToolkit.Metadata;

/// <summary>
/// Specifies a hint to the UI editor about which control type to use for editing a property,
/// overriding the default control selection based on the property's type.
/// </summary>
/// <remarks>
/// On a field, it is read only on an <c>[ObservableProperty]</c> field: the source generator copies it to the
/// generated property. <see cref="PropertyMetadataDescriptor"/> reads public properties, so on any other field it has no effect.
/// </remarks>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
public sealed class PropertyEditorHintAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PropertyEditorHintAttribute"/> class.
    /// </summary>
    /// <param name="hint">The editor hint.</param>
    public PropertyEditorHintAttribute(EditorHint hint)
    {
        Hint = hint;
    }

    /// <summary>
    /// Gets the editor hint for the property.
    /// </summary>
    public EditorHint Hint { get; }

    /// <inheritdoc />
    public override string ToString()
        => $"{nameof(Hint)}: {Hint}";
}