namespace Atc.XamlToolkit.Controls.Attributes;

/// <summary>
/// Marks a class to generate an Avalonia attached property with an explicitly specified type and name.
/// </summary>
/// <typeparam name="T">The type of the attached property.</typeparam>
/// <example>
/// <code>
/// [AttachedProperty&lt;string&gt;("Watermark", DefaultValue = "")]
/// public static partial class WatermarkBehavior
/// {
/// }
/// </code>
/// Generates:
/// <code>
/// public static readonly AttachedProperty&lt;string&gt; WatermarkProperty = ...
/// public static string GetWatermark(AvaloniaObject element) { ... }
/// public static void SetWatermark(AvaloniaObject element, string value) { ... }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class AttachedPropertyAttribute<T> : StyledPropertyBaseAttribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AttachedPropertyAttribute{T}"/> class.
    /// </summary>
    /// <param name="propertyName">The name of the attached property to generate.</param>
    public AttachedPropertyAttribute(string propertyName)
    {
        PropertyName = propertyName;
    }

    /// <summary>
    /// Gets the name of the attached property.
    /// </summary>
    public string PropertyName { get; }

    /// <summary>
    /// Gets or sets the type of the element parameter of the generated <c>Get{Name}</c> and
    /// <c>Set{Name}</c> methods, and the host type of the registration
    /// (<c>RegisterAttached&lt;TOwner, THost, TValue&gt;</c>). It must derive from
    /// <c>AvaloniaObject</c>. The default is <c>AvaloniaObject</c>.
    /// </summary>
    public Type? TargetType { get; set; }

    /// <summary>
    /// Gets or sets what the generated <c>Get{Name}</c> and <c>Set{Name}</c> methods do when
    /// they are called with a <see langword="null"/> element. The default is
    /// <see cref="NullElementHandling.Default"/>: <c>Set{Name}</c> does nothing.
    /// </summary>
    public NullElementHandling NullElementHandling { get; set; }

    /// <summary>
    /// Gets or sets the name of the element parameter of the generated <c>Get{Name}</c> and
    /// <c>Set{Name}</c> methods. The default is <c>element</c>. The name is part of the
    /// method's signature for callers that use named arguments, and it is the parameter
    /// name an <see cref="ArgumentNullException"/> reports.
    /// </summary>
    public string? ElementParameterName { get; set; }

    /// <summary>
    /// Gets the type.
    /// </summary>
    public Type Type { get; } = typeof(T);

    /// <inheritdoc/>
    public override string ToString()
        => $"{nameof(PropertyName)}: {PropertyName}, {nameof(Type)}: {Type}, {base.ToString()}";
}