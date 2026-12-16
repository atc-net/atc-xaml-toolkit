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
    /// Gets or sets a value indicating whether the commands are the portable ones of the core package
    /// (<c>PortableRelayCommand</c> and the others), as the compilation has no platform package; their
    /// generated code uses no platform type.
    /// </summary>
    public bool UsesPortableRelayCommands { get; init; }

    /// <summary>
    /// Gets or sets the expression that reads the view model's <c>IUiDispatcher</c> in generated
    /// <c>AutoSetIsBusy</c> code, e.g. <c>this.uiDispatcher</c>; null without one.
    /// </summary>
    public string? UiDispatcherMemberAccess { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether generated code raises <c>PropertyChanged</c> with cached
    /// <c>PropertyChangedEventArgs</c> fields; false keeps the by-name call of the class.
    /// </summary>
    public bool RaiseWithCachedArgs { get; init; }

    /// <summary>
    /// Gets or sets the names of the <c>IUiDispatcher</c> members when there is more than one, for
    /// diagnostic AtcXamlToolkit0015; empty otherwise.
    /// </summary>
    public EquatableArray<string> ConflictingUiDispatcherMemberNames { get; init; } = EquatableArray<string>.Empty;

    /// <summary>
    /// Gets or sets where the class is declared, for a diagnostic about the class; null when there
    /// is none to report.
    /// </summary>
    public DiagnosticLocation? ClassLocation { get; init; }

    /// <summary>
    /// Gets or sets what <c>[NotifyOnCultureChange]</c> asks for: the <c>ICultureChangeListener</c> implementation and
    /// the properties to raise when the culture changes; null when the class has no such attribute.
    /// </summary>
    public CultureChangeToGenerate? CultureChange { get; init; }

    /// <summary>
    /// Gets or sets each <c>[RelayCommand]</c> after the first that generates a command of the
    /// same name; it is left out and reported as <c>AtcXamlToolkit0001</c>.
    /// </summary>
    public EquatableArray<DuplicateCommandToReport> DuplicateCommands { get; init; } = EquatableArray<DuplicateCommandToReport>.Empty;

    /// <summary>
    /// Gets or sets each <c>[RelayCommand]</c> whose members have the names of members of a base class; it is
    /// generated with <c>new</c>, or left out, and reported as <c>AtcXamlToolkit0038</c>.
    /// </summary>
    public EquatableArray<InheritedCommandToReport> InheritedCommands { get; init; } = EquatableArray<InheritedCommandToReport>.Empty;

    /// <summary>
    /// Gets or sets the <c>DisposeCommands()</c> method to generate; null without one.
    /// </summary>
    public DisposeCommandsToGenerate? DisposeCommands { get; init; }

    /// <summary>
    /// Gets a value indicating whether there is any code to emit for the class.
    /// </summary>
    public bool HasAnythingToGenerate
        => !PropertiesToGenerate.IsEmpty ||
           !RelayCommandsToGenerate.IsEmpty ||
           CultureChange is not null;

    /// <summary>
    /// Gets a value indicating whether there is any diagnostic to report for the class.
    /// </summary>
    public bool HasAnythingToReport
        => !ConflictingUiDispatcherMemberNames.IsEmpty ||
           !DuplicateCommands.IsEmpty ||
           !InheritedCommands.IsEmpty;
}