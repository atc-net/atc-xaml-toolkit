// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.SourceGenerators.Models.FrameworkElement;

internal sealed record FrameworkElementToGenerate(
    XamlPlatform XamlPlatform,
    string NamespaceName,
    string ClassName,
    string? ClassAccessModifier,
    bool IsStatic,
    EquatableArray<AttachedPropertyToGenerate> AttachedPropertiesToGenerate,
    EquatableArray<DependencyPropertyToGenerate> DependencyPropertiesToGenerate,
    EquatableArray<RoutedEventToGenerate> RoutedEventsToGenerate,
    EquatableArray<RelayCommandToGenerate> RelayCommandsToGenerate)
    : GenerateBase(NamespaceName, ClassName, ClassAccessModifier, IsStatic)
{
    /// <summary>
    /// Gets or sets a value indicating whether the commands are the portable ones of the core package
    /// (<c>PortableRelayCommand</c> and the others), as the compilation has no platform package; their
    /// generated code uses no platform type.
    /// </summary>
    public bool UsesPortableRelayCommands { get; init; }

    /// <summary>
    /// Gets or sets what <c>[DefaultStyleKey]</c> on the class asks for; null when the attribute is absent.
    /// </summary>
    public DefaultStyleKeyToGenerate? DefaultStyleKey { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether the class declares a static constructor of its own.
    /// </summary>
    public bool HasOwnStaticConstructor { get; init; }

    /// <summary>
    /// Gets or sets the names that contain <c>PropertyChangedSubscription</c> among the members of the
    /// class and those of its base classes it can use. On Avalonia a static field keeps the
    /// subscription of a changed handler; it gets a name none of them has.
    /// </summary>
    public EquatableArray<string> TakenSubscriptionFieldNames { get; init; } = EquatableArray<string>.Empty;

    /// <summary>
    /// Gets or sets the fields marked with <c>[TemplatePartField]</c>.
    /// </summary>
    public EquatableArray<TemplatePartToGenerate> TemplatePartsToGenerate { get; init; } = EquatableArray<TemplatePartToGenerate>.Empty;

    /// <summary>
    /// Gets or sets the types given to <c>[UseDependencyPropertyTemplate]</c> that cannot be
    /// applied as a property template.
    /// </summary>
    public EquatableArray<UnusableTemplateToReport> UnusablePropertyTemplates { get; init; } = EquatableArray<UnusableTemplateToReport>.Empty;

    /// <summary>
    /// Gets or sets the members that are left out because another member generates the same name.
    /// </summary>
    public EquatableArray<DuplicateMemberToReport> DuplicateMembers { get; init; } = EquatableArray<DuplicateMemberToReport>.Empty;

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

    public EquatableArray<IgnoredOptionToReport> IgnoredTemplateOptions { get; init; } = EquatableArray<IgnoredOptionToReport>.Empty;

    /// <summary>
    /// Gets a value indicating whether there is any code to emit for the class.
    /// </summary>
    public bool HasAnythingToGenerate
        => AttachedPropertiesToGenerate.Count > 0 ||
           DependencyPropertiesToGenerate.Count > 0 ||
           RoutedEventsToGenerate.Count > 0 ||
           RelayCommandsToGenerate.Count > 0 ||
           DefaultStyleKey is not null ||
           TemplatePartsToGenerate.Count > 0;

    /// <summary>
    /// Gets a value indicating whether there is any diagnostic to report for the class.
    /// </summary>
    public bool HasAnythingToReport
        => !UnusablePropertyTemplates.IsEmpty ||
           !IgnoredTemplateOptions.IsEmpty ||
           !DuplicateMembers.IsEmpty ||
           !DuplicateCommands.IsEmpty ||
           !InheritedCommands.IsEmpty ||
           DefaultStyleKey?.OverrideNotCalledLocation is not null ||
           AttachedPropertiesToGenerate.Any(static x => !x.IgnoredOptions.IsEmpty) ||
           DependencyPropertiesToGenerate.Any(static x => !x.IgnoredOptions.IsEmpty) ||
           RoutedEventsToGenerate.Any(static x => !x.IgnoredOptions.IsEmpty);
}