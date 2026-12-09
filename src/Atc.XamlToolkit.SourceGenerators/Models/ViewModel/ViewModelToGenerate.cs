// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.SourceGenerators.Models.ViewModel;

internal sealed record ViewModelToGenerate(
    string NamespaceName,
    string ClassName,
    string? ClassAccessModifier,
    XamlPlatform XamlPlatform,
    EquatableArray<ObservablePropertyToGenerate> PropertiesToGenerate,
    EquatableArray<RelayCommandToGenerate> RelayCommandsToGenerate)
    : GenerateBase(NamespaceName, ClassName, ClassAccessModifier, IsStatic: false)
{
    /// <summary>
    /// Gets or sets the expression that reads the view model's <c>IUiDispatcher</c> in generated
    /// <c>AutoSetIsBusy</c> code, e.g. <c>this.uiDispatcher</c>; null without one.
    /// </summary>
    public string? UiDispatcherMemberAccess { get; set; }

    /// <summary>
    /// Gets or sets the names of the <c>IUiDispatcher</c> members when there is more than one, for
    /// diagnostic AtcXamlToolkit0015; empty otherwise.
    /// </summary>
    public EquatableArray<string> ConflictingUiDispatcherMemberNames { get; set; } = EquatableArray<string>.Empty;

    /// <summary>
    /// Gets or sets where the class is declared, for a diagnostic about the class; null when there
    /// is none to report.
    /// </summary>
    public DiagnosticLocation? ClassLocation { get; set; }

    /// <summary>
    /// Gets or sets each <c>[RelayCommand]</c> after the first that generates a command of the
    /// same name, reported as <c>AtcXamlToolkit0001</c>.
    /// </summary>
    public EquatableArray<DuplicateCommandToReport> DuplicateCommands { get; set; } = EquatableArray<DuplicateCommandToReport>.Empty;

    /// <summary>
    /// Gets a value indicating whether there is any diagnostic to report for the class.
    /// </summary>
    public bool HasAnythingToReport
        => !ConflictingUiDispatcherMemberNames.IsEmpty ||
           !DuplicateCommands.IsEmpty;

    public bool ContainsRelayCommandNameDuplicates
    {
        get
        {
            if (RelayCommandsToGenerate.IsEmpty)
            {
                return false;
            }

            var names = RelayCommandsToGenerate
                .Select(static x => x.CommandName)
                .ToArray();

            return names.Length != names
                .Distinct(StringComparer.Ordinal)
                .Count();
        }
    }
}