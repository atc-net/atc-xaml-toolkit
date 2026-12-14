namespace Atc.XamlToolkit.Controls.Attributes;

/// <summary>
/// Marks a private field to be transformed into a public Avalonia styled property.
/// The property name is inferred from the field name by removing common prefixes and capitalizing.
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
/// </example>
[AttributeUsage(AttributeTargets.Field, Inherited = false)]
public sealed class StyledPropertyAttribute : StyledPropertyBaseAttribute
{
    /// <summary>
    /// Gets or sets the name of the generated property. By default it is the name of the
    /// field with its first letter in upper case. State it when the field cannot have that
    /// name, for example because the class has locals or parameters of the same name.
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