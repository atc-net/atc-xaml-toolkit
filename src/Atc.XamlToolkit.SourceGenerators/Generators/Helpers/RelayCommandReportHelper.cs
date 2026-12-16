namespace Atc.XamlToolkit.SourceGenerators.Generators.Helpers;

/// <summary>
/// Reports what the three generators leave out of, or change in, the commands of a class: a command with the name of
/// one before it (<c>AtcXamlToolkit0001</c>), and one whose members have the names of members of a base class
/// (<c>AtcXamlToolkit0038</c>).
/// </summary>
internal static class RelayCommandReportHelper
{
    public static void ReportCommandProblems(
        SourceProductionContext context,
        string className,
        EquatableArray<DuplicateCommandToReport> duplicateCommands,
        EquatableArray<InheritedCommandToReport> inheritedCommands,
        Compilation compilation)
    {
        foreach (var duplicateCommand in duplicateCommands)
        {
            context.ReportDiagnostic(
                DiagnosticFactory.CreateDuplicateRelayCommandName(
                    duplicateCommand.CommandName,
                    className,
                    duplicateCommand.Location?.ToLocation(compilation)));
        }

        foreach (var inheritedCommand in inheritedCommands)
        {
            context.ReportDiagnostic(
                DiagnosticFactory.CreateCommandHidesInheritedMember(
                    inheritedCommand.CommandName,
                    inheritedCommand.MethodName,
                    inheritedCommand.HiddenMembers,
                    inheritedCommand.Outcome,
                    inheritedCommand.Location?.ToLocation(compilation)));
        }
    }
}