#pragma warning disable S2094 // Classes should not be empty
namespace Atc.XamlToolkit.AvaloniaSample.SourceGeneratorTesting.ShadowedNames.Atc;

/// <summary>
/// A namespace named like the root namespace Atc. In the namespace around it, Atc means
/// this namespace, so generated code there has to write global::Atc.
/// </summary>
public sealed class NamespaceMarker;