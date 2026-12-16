namespace Atc.XamlToolkit.SourceGenerators.Models.FrameworkElement;

/// <summary>
/// A default value the property cannot take: a <c>DefaultValue</c>, or the <c>UnsetValue</c> of
/// <c>[DirectProperty]</c>, that names a <c>PropertyDefaultValueConstants</c> constant the type of the property does
/// not have, such as <c>NaN</c> on a <c>uint</c>; or, on WPF, a <c>DefaultValue</c> or <c>DefaultValueExpression</c>
/// that the generated code writes as a value of another type.
/// </summary>
/// <param name="Problem">What is wrong with it.</param>
/// <param name="OptionName">The option that gives it: <c>DefaultValue</c>, <c>UnsetValue</c> or <c>DefaultValueExpression</c>.</param>
/// <param name="Value">The constant name as the attribute gives it, or the argument as written.</param>
/// <param name="MemberName">The field the property is generated from, or the property name the attribute on the class gives.</param>
/// <param name="TypeName">The property type: the C# keyword of a number type for a constant, else as C# shows it.</param>
/// <param name="Constants">The constants the type has, separated by commas; <c>null</c> for a value of another type.</param>
/// <param name="ValueTypeName">The type of the value the generated code writes; <c>null</c> for a constant.</param>
/// <param name="Location">Where the diagnostic points: the argument.</param>
internal sealed record DefaultValueProblemToReport(
    DefaultValueProblem Problem,
    string OptionName,
    string Value,
    string MemberName,
    string TypeName,
    string? Constants,
    string? ValueTypeName,
    DiagnosticLocation? Location);