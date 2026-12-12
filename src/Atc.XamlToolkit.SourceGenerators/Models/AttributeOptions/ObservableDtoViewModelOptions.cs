namespace Atc.XamlToolkit.SourceGenerators.Models.AttributeOptions;

/// <summary>
/// The options of an <c>[ObservableDtoViewModel]</c>, read with <see cref="AttributeArguments"/>, so the
/// inspector and the diagnostics read them the same way.
/// </summary>
/// <param name="WrittenDtoTypeName">The type written in <c>typeof</c>, for when the compiler could not bind it; <c>null</c> otherwise.</param>
/// <param name="IgnorePropertyNames"><c>IgnorePropertyNames</c>; empty when not set or <c>null</c>.</param>
/// <param name="IgnoreMethodNames"><c>IgnoreMethodNames</c>; empty when not set or <c>null</c>.</param>
/// <param name="UseIsDirty"><c>UseIsDirty</c>; <c>null</c> when not set.</param>
/// <param name="EnableValidationOnPropertyChanged">Whether <c>EnableValidationOnPropertyChanged</c> is <c>true</c>.</param>
/// <param name="EnableValidationOnInit">Whether <c>EnableValidationOnInit</c> is <c>true</c>.</param>
internal sealed record ObservableDtoViewModelOptions(
    string? WrittenDtoTypeName,
    IReadOnlyList<string> IgnorePropertyNames,
    IReadOnlyList<string> IgnoreMethodNames,
    bool? UseIsDirty,
    bool EnableValidationOnPropertyChanged,
    bool EnableValidationOnInit)
{
    /// <summary>
    /// Reads the options of an <c>[ObservableDtoViewModel]</c>.
    /// </summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The options.</returns>
    public static ObservableDtoViewModelOptions Read(AttributeData attribute)
    {
        var arguments = AttributeArguments.Of(attribute);

        return new ObservableDtoViewModelOptions(
            arguments.GetConstructorTypeOfName(),
            arguments.GetStrings(NameConstants.IgnorePropertyNames) ?? [],
            arguments.GetStrings(NameConstants.IgnoreMethodNames) ?? [],
            arguments.GetBool(NameConstants.UseIsDirty),
            arguments.GetBool(NameConstants.EnableValidationOnPropertyChanged) == true,
            arguments.GetBool(NameConstants.EnableValidationOnInit) == true);
    }
}