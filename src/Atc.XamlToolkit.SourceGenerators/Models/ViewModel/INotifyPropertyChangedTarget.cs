namespace Atc.XamlToolkit.SourceGenerators.Models.ViewModel;

/// <summary>
/// Carrier for the data the <c>[INotifyPropertyChanged]</c> emission pipeline needs:
/// the namespace, class name, and access modifier of the partial class that should
/// gain the INPC scaffolding (event + RaisePropertyChanged + OnPropertyChanged + Set&lt;T&gt;).
/// </summary>
/// <param name="NamespaceName">The namespace of the target class.</param>
/// <param name="ClassName">The name of the target class.</param>
/// <param name="AccessModifier">The access modifier of the target class.</param>
[SuppressMessage("Naming", "S101:Types should be named in PascalCase", Justification = "Name intentionally mirrors the System.ComponentModel.INotifyPropertyChanged interface for symmetry with the public attribute.")]
internal sealed record INotifyPropertyChangedTarget(
    string NamespaceName,
    string ClassName,
    string AccessModifier)
{
    public string TypeParameterList { get; init; } = string.Empty;

    public EquatableArray<string> ContainingTypeDeclarations { get; init; } = EquatableArray<string>.Empty;

    public string? HintName { get; init; }

    /// <summary>
    /// Gets the file name stem of the class: <see cref="HintName"/>, else namespace and class name.
    /// </summary>
    public string HintNameOrDefault
        => HintName ?? $"{NamespaceName}.{ClassName}";

    /// <summary>
    /// Gets or sets a value indicating whether the class is sealed. Its helper methods are
    /// then private: a protected member in a sealed class is reported by the compiler.
    /// </summary>
    public bool IsSealed { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether the generated members get XML summaries,
    /// as asked for with <c>[assembly: GenerateDocumentationDefault]</c>.
    /// </summary>
    public bool GenerateDocumentation { get; init; }

    /// <summary>
    /// Gets or sets the names of the generated members that hide a member of a base class
    /// that implements <c>INotifyPropertyChanged</c> by hand. They are declared with
    /// <c>new</c>, so the generated code has no warning.
    /// </summary>
    public EquatableArray<string> HidingMembers { get; init; } = EquatableArray<string>.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the class follows the culture: it registers with
    /// <c>CultureChange</c> when its <c>PropertyChanged</c> event gets its first subscriber.
    /// </summary>
    public bool FollowsCulture { get; init; }

    /// <summary>
    /// Gets or sets a value indicating whether the class declares <c>OnPropertyChanged(PropertyChangedEventArgs)</c>
    /// itself, so the scaffolding has no second one.
    /// </summary>
    public bool DeclaresOnPropertyChangedWithArgs { get; init; }
}