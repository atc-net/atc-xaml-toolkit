// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.SourceGenerators;

internal abstract record GenerateBase(
    string NamespaceName,
    string ClassName,
    string? ClassAccessModifier,
    bool IsStatic)
{
    /// <summary>
    /// Gets or sets the type parameter list of the class, e.g. <c>&lt;TKey, TValue&gt;</c>;
    /// empty for a non-generic class.
    /// </summary>
    public string TypeParameterList { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets the declarations of the types the class is nested in, outermost first,
    /// e.g. <c>partial class Outer&lt;T&gt;</c>; empty for a top-level class.
    /// </summary>
    public EquatableArray<string> ContainingTypeDeclarations { get; init; } = EquatableArray<string>.Empty;

    /// <summary>
    /// Gets or sets the unique file name stem of the class: namespace, containing types and
    /// class name, with the arity of generic types. Null falls back to namespace and class name.
    /// </summary>
    public string? HintName { get; init; }

    /// <summary>
    /// Gets or sets the attributes to put on the generated part of the class, each as a
    /// complete attribute list, e.g. <c>[TemplatePart(Name = "PART_X", Type = typeof(Border))]</c>.
    /// </summary>
    public EquatableArray<string> ClassAttributes { get; init; } = EquatableArray<string>.Empty;

    /// <summary>
    /// Gets or sets the base list the generated declaration adds, without the colon; empty for none.
    /// </summary>
    public string BaseList { get; init; } = string.Empty;

    /// <summary>
    /// Gets the file name stem of the class: <see cref="HintName"/>, else namespace and class name.
    /// </summary>
    public string HintNameOrDefault
        => HintName ?? $"{NamespaceName}.{ClassName}";

    public string GeneratedFileName
        => $"{HintNameOrDefault}.g.cs";
}