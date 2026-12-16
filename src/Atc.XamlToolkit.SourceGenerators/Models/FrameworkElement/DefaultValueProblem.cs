namespace Atc.XamlToolkit.SourceGenerators.Models.FrameworkElement;

/// <summary>
/// What is wrong with the default value an attribute gives a property.
/// </summary>
internal enum DefaultValueProblem
{
    /// <summary>
    /// It names a <c>PropertyDefaultValueConstants</c> constant the property type does not have. Reported as
    /// <c>AtcXamlToolkit0028</c>.
    /// </summary>
    ConstantNotOnType,

    /// <summary>
    /// The generated code writes it as a value that is not of the property type, which WPF rejects when it
    /// registers the property. Reported as <c>AtcXamlToolkit0040</c>.
    /// </summary>
    NotOfThePropertyType,
}