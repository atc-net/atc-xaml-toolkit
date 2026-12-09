namespace Atc.XamlToolkit.SourceGenerators.Models.FrameworkElement;

/// <summary>
/// A field with a framework-element attribute that the generator leaves out.
/// </summary>
/// <param name="Problem">Why it is left out.</param>
/// <param name="FieldName">The name of the field.</param>
/// <param name="AttributeName">The name of the attribute, without the Attribute suffix.</param>
/// <param name="ClassName">The name of the class that declares the field.</param>
/// <param name="Location">Where the diagnostic points: the name of the field.</param>
internal sealed record FieldProblemToReport(
    FieldProblem Problem,
    string FieldName,
    string AttributeName,
    string ClassName,
    DiagnosticLocation? Location)
{
    public bool IsRoutedEvent
        => AttributeName == NameConstants.RoutedEvent;
}