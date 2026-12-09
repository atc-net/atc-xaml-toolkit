namespace Atc.XamlToolkit.SourceGenerators.Models.FrameworkElement;

/// <summary>
/// Why the generator cannot take an attributed field.
/// </summary>
internal enum FieldProblem
{
    /// <summary>The field is not private. Reported as <c>AtcXamlToolkit0003</c>.</summary>
    NotPrivate,

    /// <summary>The field name starts with an upper-case letter. Reported as <c>AtcXamlToolkit0004</c>.</summary>
    NotCamelCase,

    /// <summary>The name of a routed event field ends with Event. Reported as <c>AtcXamlToolkit0013</c>.</summary>
    RoutedEventNameEndsWithEvent,

    /// <summary>A routed event field is not a RoutedEvent. Reported as <c>AtcXamlToolkit0013</c>.</summary>
    NotARoutedEvent,
}