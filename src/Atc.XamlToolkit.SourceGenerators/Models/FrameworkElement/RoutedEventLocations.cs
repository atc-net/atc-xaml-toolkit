namespace Atc.XamlToolkit.SourceGenerators.Models.FrameworkElement;

// The pipeline only reports, so it keeps Location: the location of a file that was not edited stays
// equal, and a DiagnosticLocation would need the compilation, which runs the output on every edit.
internal sealed record RoutedEventLocations(
    EquatableArray<(string FieldName, Location Location)> Locations);