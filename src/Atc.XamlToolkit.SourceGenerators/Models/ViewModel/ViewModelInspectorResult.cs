namespace Atc.XamlToolkit.SourceGenerators.Models.ViewModel;

internal sealed class ViewModelInspectorResult(
    List<ObservablePropertyToGenerate> propertiesToGenerate,
    List<RelayCommandToGenerate> relayCommandsToGenerate,
    List<ComputedPropertyToGenerate> computedPropertiesToGenerate)
{
    public List<ObservablePropertyToGenerate> PropertiesToGenerate { get; } = propertiesToGenerate;

    public List<RelayCommandToGenerate> RelayCommandsToGenerate { get; } = relayCommandsToGenerate;

    public List<ComputedPropertyToGenerate> ComputedPropertiesToGenerate { get; } = computedPropertiesToGenerate;

    /// <summary>
    /// Gets or sets each <c>[RelayCommand]</c> after the first that generates a command of the same name.
    /// </summary>
    public List<DuplicateCommandToReport> DuplicateCommands { get; init; } = [];

    /// <summary>
    /// Gets each <c>[RelayCommand]</c> whose members have the names of members of a base class; it is generated with
    /// <c>new</c>, or left out.
    /// </summary>
    public List<InheritedCommandToReport> InheritedCommands { get; init; } = [];

    /// <summary>
    /// Gets the <c>DisposeCommands()</c> method to generate; null without one.
    /// </summary>
    public DisposeCommandsToGenerate? DisposeCommands { get; init; }

    public bool FoundAnythingToGenerate
        => PropertiesToGenerate.Count > 0 ||
           RelayCommandsToGenerate.Count > 0;

    public override string ToString()
        => $"{nameof(PropertiesToGenerate)}.Count: {PropertiesToGenerate.Count}, {nameof(RelayCommandsToGenerate)}.Count: {RelayCommandsToGenerate.Count}, {nameof(ComputedPropertiesToGenerate)}.Count: {ComputedPropertiesToGenerate.Count}, {nameof(FoundAnythingToGenerate)}: {FoundAnythingToGenerate}";
}