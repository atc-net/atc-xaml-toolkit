namespace Atc.XamlToolkit.SourceGenerators.Models.FrameworkElement;

/// <summary>
/// An option of an attribute on the class that has no effect. Reported as
/// <c>AtcXamlToolkit0013</c>.
/// </summary>
/// <param name="Option">The option.</param>
/// <param name="MemberName">What the option is set on.</param>
/// <param name="Reason">Why it has no effect, and what to do instead.</param>
/// <param name="Location">Where the diagnostic points: the attribute.</param>
internal sealed record IgnoredOptionToReport(
    string Option,
    string MemberName,
    string Reason,
    DiagnosticLocation? Location);