namespace Atc.XamlToolkit.SourceGenerators.Models.ViewModel;

/// <summary>
/// A <c>[RelayCommand]</c> that generates a command with the name of one before it. Reported
/// as <c>AtcXamlToolkit0001</c>.
/// </summary>
/// <param name="CommandName">The name of the command.</param>
/// <param name="Location">Where the diagnostic points: the attribute.</param>
internal sealed record DuplicateCommandToReport(
    string CommandName,
    DiagnosticLocation? Location);