namespace Atc.XamlToolkit.SourceGenerators.Models.ViewModel;

/// <summary>
/// A <c>[RelayCommand]</c> whose generated members have the names of members of a base class, in a view model or a
/// control: generated with <c>new</c>, or left out, and reported as <c>AtcXamlToolkit0038</c>.
/// </summary>
/// <param name="CommandName">The name of the command.</param>
/// <param name="MethodName">The name of the method.</param>
/// <param name="HiddenMembers">The members of the base classes, as the message names them.</param>
/// <param name="Outcome">What the generator does about it, as the message says it.</param>
/// <param name="Location">Where the diagnostic points: the attribute.</param>
internal sealed record InheritedCommandToReport(
    string CommandName,
    string MethodName,
    string HiddenMembers,
    string Outcome,
    DiagnosticLocation? Location);