#pragma warning disable S2094 // Classes should not be empty
namespace Atc.XamlToolkit.AvaloniaSample.SourceGeneratorTesting.ShadowedNames.Avalonia;

// A namespace named like the root namespace Avalonia. In the namespace around it, Avalonia means
// this namespace, so generated code there has to write global::Avalonia.
public sealed class NamespaceMarker;