namespace Atc.XamlToolkit.SourceGenerators.CodeFixers.Refactorings;

/// <summary>
/// What the partial property that takes the place of a <c>[DependencyProperty]</c> or <c>[StyledProperty]</c> field looks
/// like: what the generator makes of the field, declared.
/// </summary>
/// <param name="PropertyName">The name of the property.</param>
/// <param name="AccessModifier">The accessibility of the property, such as <c>public</c> or <c>protected internal</c>.</param>
/// <param name="IsNew">Whether the property hides a member of a base class with <c>new</c>.</param>
/// <param name="SetterKeyword">The <c>set</c> accessor with its modifier, such as <c>private set</c>; <c>null</c> for
/// none.</param>
/// <param name="ArgumentIndexesToRemove">The indexes of the arguments of the attribute to remove: the options a
/// partial property declares itself.</param>
internal sealed record DependencyPropertyShape(
    string PropertyName,
    string AccessModifier,
    bool IsNew,
    string? SetterKeyword,
    IReadOnlyList<int> ArgumentIndexesToRemove);