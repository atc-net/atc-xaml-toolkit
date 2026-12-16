namespace Atc.XamlToolkit.Avalonia.Tests.XUnitTestTypes;

/// <summary>
/// A behavior derived from <c>EventToCommandBehavior</c>, whose handler is private to the base type.
/// </summary>
[SuppressMessage("Minor Code Smell", "S2094:Classes should not be empty", Justification = "The test verifies that a derived behavior works.")]
internal sealed class DerivedEventToCommandBehavior : Atc.XamlToolkit.Behaviors.EventToCommandBehavior;