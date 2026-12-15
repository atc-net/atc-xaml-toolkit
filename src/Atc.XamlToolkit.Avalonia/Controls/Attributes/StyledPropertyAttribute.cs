namespace Atc.XamlToolkit.Controls.Attributes;

/// <summary>
/// Generates an Avalonia styled property. On a private field: the property identifier field and a
/// CLR property named after the field, without a leading underscore and with its first letter in
/// upper case. On a partial property: the property identifier field and the implementation of the
/// property, which reads and writes the styled property; the property keeps the name, modifiers
/// and accessor accessibility it is declared with.
/// </summary>
/// <example>
/// <code>
/// [StyledProperty(PropertyChangedCallback = nameof(OnNameChanged))]
/// private string name;
/// </code>
/// Generates:
/// <code>
/// public static readonly StyledProperty&lt;string&gt; NameProperty = ...
/// public string Name { get; set; }
/// </code>
/// Or, on a partial property:
/// <code>
/// [StyledProperty(DefaultValue = "Hello")]
/// public partial string Text { get; set; }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = false)]
public sealed class StyledPropertyAttribute : StyledPropertyBaseAttribute
{
    /// <summary>
    /// Gets or sets the name of the generated property. By default it is the name of the
    /// field with its first letter in upper case. State it when the field cannot have that
    /// name, for example because the class has locals or parameters of the same name.
    /// It has no effect on a partial property, which has the name it is declared with.
    /// </summary>
    public string? PropertyName { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the property takes part in data validation:
    /// <c>enableDataValidation: true</c> in the registration, so the errors of a binding to it
    /// (an exception from the source's setter, <c>INotifyDataErrorInfo</c>) are reported to the
    /// control. A <c>DataValidationErrors</c> around the control, in its template, displays them.
    /// Usually combined with a two-way <see cref="StyledPropertyBaseAttribute.DefaultBindingMode"/>.
    /// The default is <c>false</c>.
    /// </summary>
    public bool EnableDataValidation { get; set; }
}