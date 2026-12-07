namespace Atc.XamlToolkit.SourceGenerators.Inspectors;

/// <summary>
/// The view model's <c>IUiDispatcher</c> member for generated <c>AutoSetIsBusy</c> code.
/// </summary>
/// <param name="MemberAccess">The expression that reads the member, e.g. <c>this.uiDispatcher</c>; null when there is none, or more than one.</param>
/// <param name="ConflictingMemberNames">The names of the members when more than one qualifies.</param>
internal sealed record UiDispatcherMemberInspectorResult(
    string? MemberAccess,
    EquatableArray<string> ConflictingMemberNames)
{
    public static UiDispatcherMemberInspectorResult None { get; } = new(null, EquatableArray<string>.Empty);
}