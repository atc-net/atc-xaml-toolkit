// ReSharper disable RedundantAttributeUsageProperty
// ReSharper disable UnusedMember.Global
namespace Atc.XamlToolkit.Controls.Attributes;

/// <summary>
/// Generates a dependency property. On a private field: the property identifier field and a CLR
/// property named after the field. On a partial property: the property identifier field and the
/// implementation of the property, which reads and writes the dependency property; the property
/// keeps the name, modifiers and accessor accessibility it is declared with.
/// </summary>
/// <example>
/// <code>
/// [DependencyProperty(DefaultValue = "Hello")]
/// public partial string Text { get; set; }
/// </code>
/// </example>
[SuppressMessage("Performance", "CA1813:Avoid unsealed attributes", Justification = "OK - inherits for AttachedPropertyAttribute")]
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
public class DependencyPropertyAttribute : DependencyPropertyBaseAttribute
{
    /// <summary>
    /// Gets or sets the name of the generated property. By default it is the name of the
    /// field with its first letter in upper case. State it when the field cannot have that
    /// name, for example because the class has locals or parameters of the same name.
    /// It has no effect on a partial property, which has the name it is declared with.
    /// </summary>
    public string? PropertyName { get; set; }
}