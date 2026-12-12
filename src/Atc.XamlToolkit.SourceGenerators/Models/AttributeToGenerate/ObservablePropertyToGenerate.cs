// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.SourceGenerators.Models.ToGenerate;

internal sealed record ObservablePropertyToGenerate(
    string Name,
    string Type,
    string BackingFieldName,
    bool IsReadOnly)
{
    public EquatableArray<string> PropertyNamesToInvalidate { get; init; } = EquatableArray<string>.Empty;

    public EquatableArray<string> CommandNamesToInvalidate { get; init; } = EquatableArray<string>.Empty;

    public string? BeforeChangedCallback { get; init; }

    public string? AfterChangedCallback { get; init; }

    public bool BroadcastOnChange { get; init; }

    public bool UseIsDirty { get; init; }

    public bool IsRequired { get; init; }

    public bool GeneratePartialHooks { get; init; }

    public bool GenerateDocumentation { get; init; }

    public bool ValidatesOnChange { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether the setter must compare with
    /// <c>EqualityComparer&lt;T&gt;.Default</c> because the type has no <c>==</c> operator.
    /// </summary>
    public bool UseEqualityComparer { get; init; }

    /// <summary>
    /// Gets or sets the C# modifier of the property's setter, e.g. <c>private</c>;
    /// empty for a setter that is as accessible as the property.
    /// </summary>
    public string SetterAccessModifier { get; init; } = string.Empty;

    public EquatableArray<string> CustomAttributes { get; init; } = EquatableArray<string>.Empty;

    /// <summary>
    /// Gets or sets the namespaces the generated file must import for the copied attributes and
    /// the callback text, which is copied as written.
    /// </summary>
    public EquatableArray<string> RequiredNamespaces { get; init; } = EquatableArray<string>.Empty;

    /// <summary>
    /// Gets or sets the <c>using static</c> and alias directives, without <c>using</c>, the generated file must
    /// have for the callback text, which is copied as written.
    /// </summary>
    public EquatableArray<string> UsingDirectives { get; init; } = EquatableArray<string>.Empty;

    public EquatableArray<string> DocumentationComments { get; init; } = EquatableArray<string>.Empty;
}