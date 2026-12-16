namespace Atc.XamlToolkit.SourceGenerators.Models.FrameworkElement;

/// <summary>
/// A <c>DefaultValue</c>, or the <c>UnsetValue</c> of <c>[DirectProperty]</c>, that names a
/// <c>PropertyDefaultValueConstants</c> constant the type of the property does not have, such as <c>NaN</c> on a <c>uint</c>.
/// </summary>
/// <param name="OptionName">The option that names the constant: <c>DefaultValue</c> or <c>UnsetValue</c>.</param>
/// <param name="Value">The constant name, as the attribute gives it.</param>
/// <param name="MemberName">The field the property is generated from, or the property name the attribute on the class gives.</param>
/// <param name="TypeName">The C# keyword of the property type, such as <c>uint</c>.</param>
/// <param name="Constants">The constants the type has, separated by commas.</param>
/// <param name="Location">Where the diagnostic points: the argument.</param>
internal sealed record DefaultValueProblemToReport(
    string OptionName,
    string Value,
    string MemberName,
    string TypeName,
    string Constants,
    DiagnosticLocation? Location);