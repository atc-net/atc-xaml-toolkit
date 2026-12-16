#pragma warning disable S2094 // Classes should not be empty
namespace Atc.XamlToolkit.WinUISample.SourceGeneratorTesting.ShadowedNames.Microsoft;

/// <summary>
/// A namespace named like the root namespace Microsoft. In the namespace around it, Microsoft means
/// this namespace, so generated code there has to write global::Microsoft.
/// </summary>
public sealed class NamespaceMarker;