namespace Atc.XamlToolkit.SourceGenerators.Models.FrameworkElement;

/// <summary>
/// A type given to <c>[UseDependencyPropertyTemplate]</c> that cannot be applied as a property
/// template. Reported as <c>AtcXamlToolkit0012</c>.
/// </summary>
/// <param name="TemplateName">The name of the type.</param>
/// <param name="Location">Where the diagnostic points: the attribute that names the type.</param>
internal sealed record UnusableTemplateToReport(
    string TemplateName,
    DiagnosticLocation? Location);