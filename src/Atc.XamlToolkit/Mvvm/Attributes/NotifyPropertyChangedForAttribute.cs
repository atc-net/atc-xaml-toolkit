// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.Mvvm;

/// <summary>
/// Indicates that when the observable property changes (an <see cref="ObservablePropertyAttribute"/>
/// field or partial property), notifications should also be raised for the specified dependent properties.
/// </summary>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = true)]
public sealed class NotifyPropertyChangedForAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NotifyPropertyChangedForAttribute"/> class.
    /// </summary>
    /// <param name="dependentProperties">
    /// The names of the dependent properties that should also raise a property change notification.
    /// </param>
    public NotifyPropertyChangedForAttribute(
        params string[] dependentProperties)
    {
        DependentProperties = dependentProperties;
    }

    /// <summary>
    /// Gets the dependent property names.
    /// </summary>
    public string[] DependentProperties { get; }

    /// <inheritdoc />
    public override string ToString()
        => $"{nameof(DependentProperties)}: {DependentProperties}";
}