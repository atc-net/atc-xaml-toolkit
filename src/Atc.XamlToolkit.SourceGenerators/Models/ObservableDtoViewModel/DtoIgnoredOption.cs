// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.SourceGenerators.Models.ObservableDtoViewModel;

/// <summary>
/// An option of <c>[ObservableDtoViewModel]</c> that has no effect, reported as <c>AtcXamlToolkit0013</c>.
/// </summary>
/// <param name="Option">The name of the option.</param>
/// <param name="Reason">Why it has no effect.</param>
/// <param name="Location">Where the option is set.</param>
internal sealed record DtoIgnoredOption(
    string Option,
    string Reason,
    DiagnosticLocation? Location);