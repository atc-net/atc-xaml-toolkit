namespace Atc.XamlToolkit.SourceGenerators.CodeFixers.Refactorings;

/// <summary>
/// What the partial property that takes the place of an <c>[ObservableProperty]</c> field looks like: what the
/// options only a field may have (the name, <c>SetterAccessModifier</c>, <c>IsRequired</c>) become, and which
/// attributes of the field move to it as they are and which stay on the backing field (<c>[field: ...]</c>).
/// </summary>
/// <param name="PropertyName">The name of the property: the field's, or the one the attribute gives.</param>
/// <param name="IsRequired">Whether the property is <c>required</c>.</param>
/// <param name="SetterAccessModifier">The modifier of the <c>set</c> accessor; empty for none.</param>
/// <param name="AttributeListIndex">The index of the attribute list with the <c>[ObservableProperty]</c>.</param>
/// <param name="AttributeIndex">The index of the <c>[ObservableProperty]</c> in its list.</param>
/// <param name="ArgumentIndexesToRemove">The indexes of the arguments of the <c>[ObservableProperty]</c> to remove.</param>
/// <param name="FieldOnlyAttributes">The attributes not valid on a property, by list and index in the list.</param>
internal sealed record PartialPropertyShape(
    string PropertyName,
    bool IsRequired,
    string SetterAccessModifier,
    int AttributeListIndex,
    int AttributeIndex,
    IReadOnlyList<int> ArgumentIndexesToRemove,
    IReadOnlyCollection<(int ListIndex, int AttributeIndex)> FieldOnlyAttributes);