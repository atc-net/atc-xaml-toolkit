namespace Atc.XamlToolkit.SourceGenerators.Models.AttributeToGenerate;

/// <summary>
/// An option that was set on an attribute but has no effect. Reported as <c>AtcXamlToolkit0013</c>.
/// </summary>
/// <param name="Option">The name of the option.</param>
/// <param name="Reason">Why it has no effect, and what to do instead.</param>
internal sealed record IgnoredOption(
    string Option,
    string Reason);