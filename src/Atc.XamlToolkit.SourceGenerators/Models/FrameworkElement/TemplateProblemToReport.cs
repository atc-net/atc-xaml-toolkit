namespace Atc.XamlToolkit.SourceGenerators.Models.FrameworkElement;

/// <summary>
/// An attribute in a property template that has no effect: a template only gives the classes
/// that use it its attributed property and routed event fields. Reported as
/// <c>AtcXamlToolkit0020</c>.
/// </summary>
/// <param name="AttributeName">The name of the attribute, without the Attribute suffix.</param>
/// <param name="TemplateName">The name of the template.</param>
/// <param name="Reason">Why it has no effect, and what to do instead.</param>
/// <param name="Location">Where the diagnostic points: the attribute.</param>
internal sealed record TemplateProblemToReport(
    string AttributeName,
    string TemplateName,
    string Reason,
    DiagnosticLocation? Location);