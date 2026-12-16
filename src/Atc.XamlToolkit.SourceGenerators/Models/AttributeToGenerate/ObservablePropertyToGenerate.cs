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

    /// <summary>
    /// Gets or sets a value indicating whether the old value of the two-value partial hooks is written <c>T?</c>, as in
    /// CommunityToolkit.Mvvm: the type is a reference type, or a type parameter that may be one, written without
    /// <c>?</c> where nullable annotations are on, and the backing field may not be set yet.
    /// </summary>
    public bool OldValueIsNullable { get; init; }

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

    /// <summary>
    /// Gets or sets the C# modifier of a partial property's getter as written, e.g. <c>private</c>;
    /// empty for a getter that is as accessible as the property.
    /// </summary>
    public string GetterAccessModifier { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets the modifiers of the partial property the generator implements, as written on its
    /// declaration and without <c>partial</c>, each followed by a space (<c>"public required "</c>);
    /// <see langword="null"/> for a property made from a field.
    /// </summary>
    public string? PartialPropertyModifiers { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether the property is <c>[Obsolete]</c> or <c>[Experimental]</c>
    /// by an attribute the generator does not copy (one on a partial property): only its own setter may
    /// name it without a diagnostic, so it raises <c>PropertyChanged</c> by name.
    /// </summary>
    public bool RaisesByName { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether the partial property is declared where nullable annotations are
    /// off: its implementation is written in a <c>#nullable disable</c> region too, or the compiler would take
    /// its reference type as not nullable there and warn about the backing field.
    /// </summary>
    public bool NullableAnnotationsDisabled { get; init; }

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