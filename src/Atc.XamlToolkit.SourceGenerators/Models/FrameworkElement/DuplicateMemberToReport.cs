namespace Atc.XamlToolkit.SourceGenerators.Models.FrameworkElement;

/// <summary>
/// A member that is not generated because another member of the class, or of a property
/// template it uses, generates the same name. Reported as <c>AtcXamlToolkit0019</c>.
/// </summary>
/// <param name="Name">The name both members would generate.</param>
/// <param name="Reason">Which member is left out, for which other, and how to resolve it.</param>
/// <param name="Location">Where the diagnostic points.</param>
internal sealed record DuplicateMemberToReport(
    string Name,
    string Reason,
    DiagnosticLocation? Location);