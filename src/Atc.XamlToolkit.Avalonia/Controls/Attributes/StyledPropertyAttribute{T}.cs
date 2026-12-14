namespace Atc.XamlToolkit.Controls.Attributes;

/// <summary>
/// Marks a class to generate an Avalonia styled property with an explicitly specified type and name.
/// Multiple attributes can be applied to generate multiple properties.
/// </summary>
/// <typeparam name="T">The type of the property.</typeparam>
/// <example>
/// <code>
/// [StyledProperty&lt;string&gt;("Title", DefaultValue = "")]
/// [StyledProperty&lt;int&gt;("Count", DefaultValue = 0)]
/// public partial class MyControl : UserControl
/// {
/// }
/// </code>
/// Generates:
/// <code>
/// public static readonly StyledProperty&lt;string&gt; TitleProperty = ...
/// public string Title { get; set; }
/// public static readonly StyledProperty&lt;int&gt; CountProperty = ...
/// public int Count { get; set; }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class StyledPropertyAttribute<T> : StyledPropertyBaseAttribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StyledPropertyAttribute{T}"/> class.
    /// </summary>
    /// <param name="propertyName">The name of the property to generate.</param>
    public StyledPropertyAttribute(string propertyName)
    {
        PropertyName = propertyName;
    }

    /// <summary>
    /// Gets the name of the property.
    /// </summary>
    public string PropertyName { get; }

    /// <summary>
    /// Gets or sets a value indicating whether the property takes part in data validation:
    /// <c>enableDataValidation: true</c> in the registration, so the errors of a binding to it
    /// (an exception from the source's setter, <c>INotifyDataErrorInfo</c>) are reported to the
    /// control. A <c>DataValidationErrors</c> around the control, in its template, displays them.
    /// Usually combined with a two-way <see cref="StyledPropertyBaseAttribute.DefaultBindingMode"/>.
    /// The default is <c>false</c>.
    /// </summary>
    public bool EnableDataValidation { get; set; }

    /// <summary>
    /// Gets the type.
    /// </summary>
    public Type Type { get; } = typeof(T);

    /// <inheritdoc/>
    public override string ToString()
        => $"{nameof(PropertyName)}: {PropertyName}, {nameof(Type)}: {Type}, {base.ToString()}";
}