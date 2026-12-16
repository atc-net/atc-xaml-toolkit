namespace Atc.XamlToolkit.SourceGenerators.Models.FrameworkElement;

/// <summary>
/// A field or partial property with a framework-element attribute that the generator leaves out, or takes with a
/// part that has no effect.
/// </summary>
/// <param name="Problem">What is wrong with it.</param>
/// <param name="MemberName">The name of the field or property.</param>
/// <param name="AttributeName">The name of the attribute, without the Attribute suffix.</param>
/// <param name="ClassName">The name of the class that declares the member.</param>
/// <param name="Reason">
/// Why the property cannot be implemented, for <see cref="MemberProblem.PartialPropertyNotImplementable"/>, or why a
/// direct property is left out, for <see cref="MemberProblem.DirectPropertyLeftOut"/>.
/// </param>
/// <param name="Location">Where the diagnostic points: the name of the member, or the initializer.</param>
internal sealed record MemberProblemToReport(
    MemberProblem Problem,
    string MemberName,
    string AttributeName,
    string ClassName,
    string? Reason,
    DiagnosticLocation? Location)
{
    public bool IsRoutedEvent
        => AttributeName == NameConstants.RoutedEvent;
}