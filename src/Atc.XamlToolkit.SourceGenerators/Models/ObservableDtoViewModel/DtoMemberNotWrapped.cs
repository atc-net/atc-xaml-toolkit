// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.SourceGenerators.Models.ObservableDtoViewModel;

/// <summary>
/// A DTO member the view model does not wrap, reported as <c>AtcXamlToolkit0018</c>.
/// </summary>
/// <param name="MemberName">The name of the DTO member.</param>
/// <param name="Reason">Why it is not wrapped.</param>
internal sealed record DtoMemberNotWrapped(
    string MemberName,
    string Reason);