namespace Atc.XamlToolkit.SourceGenerators.Models.ViewModel;

/// <summary>
/// The commands of a class's <c>[RelayCommand]</c> methods, what is reported about them, and its
/// <c>DisposeCommands()</c>.
/// </summary>
/// <param name="commands">The commands to generate.</param>
internal sealed class RelayCommandInspectorResult(
    List<RelayCommandToGenerate> commands)
{
    public List<RelayCommandToGenerate> Commands { get; } = commands;

    /// <summary>
    /// Gets each <c>[RelayCommand]</c> after the first that generates a command of the same name; it is left out and
    /// reported as <c>AtcXamlToolkit0001</c>.
    /// </summary>
    public List<DuplicateCommandToReport> DuplicateCommands { get; init; } = [];

    /// <summary>
    /// Gets each <c>[RelayCommand]</c> whose members have the names of members of a base class; it is generated with
    /// <c>new</c>, or left out, and reported as <c>AtcXamlToolkit0038</c>.
    /// </summary>
    public List<InheritedCommandToReport> InheritedCommands { get; init; } = [];

    /// <summary>
    /// Gets the <c>DisposeCommands()</c> method to generate; null without one.
    /// </summary>
    public DisposeCommandsToGenerate? DisposeCommands { get; init; }
}