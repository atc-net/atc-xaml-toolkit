namespace Atc.XamlToolkit.SourceGenerators.Models.ViewModel;

/// <summary>
/// A property metadata attribute, such as <c>[PropertyDisplay]</c>, on a field without
/// <c>[ObservableProperty]</c>, where nothing reads it.
/// </summary>
/// <param name="AttributeName">The name of the attribute, without the Attribute suffix.</param>
/// <param name="FieldName">The name of the field.</param>
/// <param name="Location">Where the diagnostic points: the attribute.</param>
internal sealed record MetadataAttributeOnFieldToReport(
    string AttributeName,
    string FieldName,
    DiagnosticLocation? Location);