namespace Atc.XamlToolkit.Behaviors;

/// <summary>
/// The routed event identifiers of WinUI, which <see cref="UIElement.AddHandler(RoutedEvent, object, bool)"/> takes.
/// A <see cref="RoutedEvent"/> has no name, and only <see cref="UIElement"/> declares identifiers (no other type can
/// register a routed event), so the list is fixed; <c>UiElementRoutedEventsTests</c> checks it against the WinUI assembly.
/// </summary>
internal static class UiElementRoutedEvents
{
    /// <summary>
    /// Gets the routed event identifier of the <see cref="UIElement"/> event with the name given.
    /// </summary>
    /// <param name="eventName">The name of the event, such as <c>KeyDown</c>.</param>
    /// <returns>The identifier, or <see langword="null"/> when the event is not a routed event with an identifier.</returns>
    public static RoutedEvent? Find(string eventName)
        => eventName switch
        {
            nameof(UIElement.BringIntoViewRequested) => UIElement.BringIntoViewRequestedEvent,
            nameof(UIElement.CharacterReceived) => UIElement.CharacterReceivedEvent,
            nameof(UIElement.ContextRequested) => UIElement.ContextRequestedEvent,
            nameof(UIElement.DoubleTapped) => UIElement.DoubleTappedEvent,
            nameof(UIElement.DragEnter) => UIElement.DragEnterEvent,
            nameof(UIElement.DragLeave) => UIElement.DragLeaveEvent,
            nameof(UIElement.DragOver) => UIElement.DragOverEvent,
            nameof(UIElement.Drop) => UIElement.DropEvent,
            nameof(UIElement.GettingFocus) => UIElement.GettingFocusEvent,
            nameof(UIElement.Holding) => UIElement.HoldingEvent,
            nameof(UIElement.KeyDown) => UIElement.KeyDownEvent,
            nameof(UIElement.KeyUp) => UIElement.KeyUpEvent,
            nameof(UIElement.LosingFocus) => UIElement.LosingFocusEvent,
            nameof(UIElement.ManipulationCompleted) => UIElement.ManipulationCompletedEvent,
            nameof(UIElement.ManipulationDelta) => UIElement.ManipulationDeltaEvent,
            nameof(UIElement.ManipulationInertiaStarting) => UIElement.ManipulationInertiaStartingEvent,
            nameof(UIElement.ManipulationStarted) => UIElement.ManipulationStartedEvent,
            nameof(UIElement.ManipulationStarting) => UIElement.ManipulationStartingEvent,
            nameof(UIElement.NoFocusCandidateFound) => UIElement.NoFocusCandidateFoundEvent,
            nameof(UIElement.PointerCanceled) => UIElement.PointerCanceledEvent,
            nameof(UIElement.PointerCaptureLost) => UIElement.PointerCaptureLostEvent,
            nameof(UIElement.PointerEntered) => UIElement.PointerEnteredEvent,
            nameof(UIElement.PointerExited) => UIElement.PointerExitedEvent,
            nameof(UIElement.PointerMoved) => UIElement.PointerMovedEvent,
            nameof(UIElement.PointerPressed) => UIElement.PointerPressedEvent,
            nameof(UIElement.PointerReleased) => UIElement.PointerReleasedEvent,
            nameof(UIElement.PointerWheelChanged) => UIElement.PointerWheelChangedEvent,
            nameof(UIElement.PreviewKeyDown) => UIElement.PreviewKeyDownEvent,
            nameof(UIElement.PreviewKeyUp) => UIElement.PreviewKeyUpEvent,
            nameof(UIElement.RightTapped) => UIElement.RightTappedEvent,
            nameof(UIElement.Tapped) => UIElement.TappedEvent,
            _ => null,
        };
}