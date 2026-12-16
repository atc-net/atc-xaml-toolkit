namespace Atc.XamlToolkit.SourceGenerators.Models.FrameworkElement;

/// <summary>
/// Why the generator cannot take an attributed field or partial property as written.
/// </summary>
internal enum MemberProblem
{
    /// <summary>The field is not private. Reported as <c>AtcXamlToolkit0003</c>.</summary>
    NotPrivate,

    /// <summary>The field name starts with an upper-case letter. Reported as <c>AtcXamlToolkit0004</c>.</summary>
    NotCamelCase,

    /// <summary>The name of a routed event field ends with Event. Reported as <c>AtcXamlToolkit0013</c>.</summary>
    RoutedEventNameEndsWithEvent,

    /// <summary>A routed event field is not a RoutedEvent. Reported as <c>AtcXamlToolkit0013</c>.</summary>
    NotARoutedEvent,

    /// <summary>The generator cannot implement the property. Reported as <c>AtcXamlToolkit0030</c>.</summary>
    PartialPropertyNotImplementable,

    /// <summary>
    /// A partial property has an initializer, which the compiler refuses (CS8050), as the implementation keeps no
    /// value of its own. Reported as <c>AtcXamlToolkit0013</c>, with the option that sets the initial value.
    /// </summary>
    PartialPropertyInitializer,

    /// <summary>
    /// A partial property that keeps its value in the backing field of the <c>field</c> keyword, as a direct property
    /// does, is declared before C# 14. Reported as <c>AtcXamlToolkit0031</c>.
    /// </summary>
    PartialPropertyNeedsCSharp14,

    /// <summary>
    /// A <c>[DirectProperty]</c> field the generated setter cannot write, or a member that carries another property
    /// attribute too. Reported as <c>AtcXamlToolkit0013</c>, with the reason.
    /// </summary>
    DirectPropertyLeftOut,

    /// <summary>
    /// A <c>[DirectProperty]</c> in a class that does not derive from <c>AvaloniaObject</c>. Reported as
    /// <c>AtcXamlToolkit0039</c>.
    /// </summary>
    DirectPropertyOwnerNotAvaloniaObject,
}