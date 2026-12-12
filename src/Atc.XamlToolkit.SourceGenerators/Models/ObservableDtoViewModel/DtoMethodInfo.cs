// ReSharper disable CheckNamespace
namespace Atc.XamlToolkit.SourceGenerators.Models.ObservableDtoViewModel;

internal sealed record DtoMethodInfo(
    string Name,
    string ReturnType,
    EquatableArray<DtoMethodParameterInfo> Parameters)
{
    /// <summary>
    /// Gets or sets the method's <c>[Obsolete]</c> attribute, without the brackets, to put on
    /// the wrapper method; null when the method is not obsolete.
    /// </summary>
    public string? ObsoleteAttribute { get; init; }

    /// <summary>
    /// Gets or sets what tells the method apart from its overloads, to find a member of the
    /// view model it cannot be declared next to.
    /// </summary>
    public string SignatureKey { get; init; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the method is declared by a base type of the
    /// DTO. Such a method is left out without a warning when it cannot be wrapped.
    /// </summary>
    public bool IsInherited { get; init; }
}