// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.SourceGenerators.Models.ObservableDtoViewModel;

internal sealed record ObservableDtoViewModelToGenerate(
    string NamespaceName,
    string ClassName,
    string? ClassAccessModifier,
    string DtoTypeName,
    bool IsDtoRecord,
    bool HasCustomToString,
    bool UseIsDirty,
    bool EnableValidationOnPropertyChanged,
    bool EnableValidationOnInit,
    EquatableArray<DtoPropertyInfo> Properties,
    EquatableArray<DtoMethodInfo> Methods,
    EquatableArray<ObservablePropertyToGenerate> CustomProperties,
    EquatableArray<RelayCommandToGenerate> CustomCommands,
    EquatableArray<ComputedPropertyToGenerate> ComputedProperties,
    XamlPlatform XamlPlatform)
    : GenerateBase(NamespaceName, ClassName, ClassAccessModifier, IsStatic: false)
{
    /// <summary>
    /// Gets or sets a value indicating whether the commands are the portable ones of the core package
    /// (<c>PortableRelayCommand</c> and the others), as the compilation has no platform package; their
    /// generated code uses no platform type.
    /// </summary>
    public bool UsesPortableRelayCommands { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether the DTO is a value type, which the view model
    /// holds in a field that is not readonly.
    /// </summary>
    public bool IsDtoValueType { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether generated code raises <c>PropertyChanged</c> with cached
    /// <c>PropertyChangedEventArgs</c> fields; false keeps the by-name call of the class.
    /// </summary>
    public bool RaiseWithCachedArgs { get; init; }

    /// <summary>
    /// Gets or sets where the <c>[ObservableDtoViewModel]</c> attribute is, for the diagnostics
    /// about the DTO's members. It is only set when there is something to report, so that
    /// moving the class within its file does not change the model.
    /// </summary>
    public DiagnosticLocation? AttributeLocation { get; init; }

    /// <summary>
    /// Gets or sets the DTO members the view model does not wrap, reported as <c>AtcXamlToolkit0018</c>.
    /// </summary>
    public EquatableArray<DtoMemberNotWrapped> MembersNotWrapped { get; init; } = EquatableArray<DtoMemberNotWrapped>.Empty;

    /// <summary>
    /// Gets or sets the options of the attribute that have no effect, reported as <c>AtcXamlToolkit0013</c>.
    /// </summary>
    public EquatableArray<DtoIgnoredOption> IgnoredOptions { get; init; } = EquatableArray<DtoIgnoredOption>.Empty;

    /// <summary>
    /// Gets or sets the <c>[RelayCommand]</c> methods whose command has the name of one before them,
    /// left out and reported as <c>AtcXamlToolkit0001</c>.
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
    /// Gets a value indicating whether there is any diagnostic to report for the class.
    /// </summary>
    public bool HasAnythingToReport
        => !MembersNotWrapped.IsEmpty ||
           !IgnoredOptions.IsEmpty ||
           !DuplicateCommands.IsEmpty ||
           !InheritedCommands.IsEmpty;
}