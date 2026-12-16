namespace Atc.XamlToolkit.SourceGenerators.Models.FrameworkElement;

internal sealed class FrameworkElementInspectorResult(
    bool isStatic,
    List<AttachedPropertyToGenerate> attachedPropertiesToGenerate,
    List<DependencyPropertyToGenerate> dependencyPropertiesToGenerate,
    List<RoutedEventToGenerate> routedEventsToGenerate,
    List<RelayCommandToGenerate> relayCommandsToGenerate)
{
    public List<AttachedPropertyToGenerate> AttachedPropertiesToGenerate { get; } = attachedPropertiesToGenerate;

    public List<DependencyPropertyToGenerate> DependencyPropertiesToGenerate { get; } = dependencyPropertiesToGenerate;

    public List<RoutedEventToGenerate> RoutedEventsToGenerate { get; } = routedEventsToGenerate;

    public List<RelayCommandToGenerate> RelayCommandsToGenerate { get; } = relayCommandsToGenerate;

    /// <summary>
    /// Gets the members that are left out because another member generates the same name.
    /// </summary>
    public List<DuplicateMemberToReport> DuplicateMembers { get; init; } = [];

    /// <summary>
    /// Gets each <c>[RelayCommand]</c> after the first that generates a command of the same name;
    /// it is left out.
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
        => AttachedPropertiesToGenerate.Count > 0 ||
           DependencyPropertiesToGenerate.Count > 0 ||
           RoutedEventsToGenerate.Count > 0 ||
           RelayCommandsToGenerate.Count > 0;

    public bool IsStatic { get; } = isStatic;

    public override string ToString()
        => $"{nameof(IsStatic)}: {IsStatic}, {nameof(AttachedPropertiesToGenerate)}.Count: {AttachedPropertiesToGenerate.Count}, {nameof(DependencyPropertiesToGenerate)}.Count: {DependencyPropertiesToGenerate.Count}, {nameof(RoutedEventsToGenerate)}.Count: {RoutedEventsToGenerate.Count}, {nameof(RelayCommandsToGenerate)}.Count: {RelayCommandsToGenerate.Count}";
}