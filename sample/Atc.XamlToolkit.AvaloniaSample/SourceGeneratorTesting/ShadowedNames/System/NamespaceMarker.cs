#pragma warning disable S2094 // Classes should not be empty
namespace Atc.XamlToolkit.AvaloniaSample.SourceGeneratorTesting.ShadowedNames.System;

/// <summary>
/// A namespace named like the root namespace System. In the namespace around it, System means
/// this namespace, so generated code there has to write global::System.
/// </summary>
public sealed class NamespaceMarker;