namespace Atc.XamlToolkit.Behaviors;

/// <summary>
/// Marks WinUI event args handled. They have no common type with <c>Handled</c> (<see cref="RoutedEventArgs"/> has
/// none), so this is a table of every type of the WinUI assembly that has one, and
/// <see cref="System.ComponentModel.HandledEventArgs"/>; <c>HandledEventArgsSettersTests</c> checks it against the
/// WinUI assembly. A table, not reflection on a <c>Handled</c> property, so trimming keeps what it uses.
/// </summary>
internal static class HandledEventArgsSetters
{
    private static readonly System.Collections.Frozen.FrozenDictionary<Type, Action<object>> Setters =
        System.Collections.Frozen.FrozenDictionary.ToFrozenDictionary(new Dictionary<Type, Action<object>>
        {
            [typeof(global::Microsoft.UI.Xaml.BringIntoViewRequestedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.BringIntoViewRequestedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.DataContextChangedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.DataContextChangedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.DragEventArgs)] = static e => ((global::Microsoft.UI.Xaml.DragEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.UnhandledExceptionEventArgs)] = static e => ((global::Microsoft.UI.Xaml.UnhandledExceptionEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.WindowActivatedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.WindowActivatedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.WindowEventArgs)] = static e => ((global::Microsoft.UI.Xaml.WindowEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.WindowSizeChangedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.WindowSizeChangedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.WindowVisibilityChangedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.WindowVisibilityChangedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Controls.ComboBoxTextSubmittedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Controls.ComboBoxTextSubmittedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Controls.ContainerContentChangingEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Controls.ContainerContentChangingEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Controls.ContextMenuEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Controls.ContextMenuEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Controls.FocusEngagedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Controls.FocusEngagedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Controls.Primitives.ScrollControllerPanRequestedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Controls.Primitives.ScrollControllerPanRequestedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Controls.TextControlCopyingToClipboardEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Controls.TextControlCopyingToClipboardEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Controls.TextControlCuttingToClipboardEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Controls.TextControlCuttingToClipboardEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Controls.TextControlPasteEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Controls.TextControlPasteEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Controls.TreeViewItemInvokedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Controls.TreeViewItemInvokedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Input.AccessKeyInvokedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Input.AccessKeyInvokedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Input.CharacterReceivedRoutedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Input.CharacterReceivedRoutedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Input.ContextRequestedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Input.ContextRequestedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Input.DoubleTappedRoutedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Input.DoubleTappedRoutedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Input.GettingFocusEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Input.GettingFocusEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Input.HoldingRoutedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Input.HoldingRoutedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Input.KeyboardAcceleratorInvokedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Input.KeyboardAcceleratorInvokedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Input.KeyRoutedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Input.KeyRoutedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Input.LosingFocusEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Input.LosingFocusEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Input.ManipulationCompletedRoutedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Input.ManipulationCompletedRoutedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Input.ManipulationDeltaRoutedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Input.ManipulationDeltaRoutedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Input.ManipulationInertiaStartingRoutedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Input.ManipulationInertiaStartingRoutedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Input.ManipulationStartedRoutedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Input.ManipulationStartedRoutedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Input.ManipulationStartingRoutedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Input.ManipulationStartingRoutedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Input.NoFocusCandidateFoundEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Input.NoFocusCandidateFoundEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Input.PointerRoutedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Input.PointerRoutedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Input.ProcessKeyboardAcceleratorEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Input.ProcessKeyboardAcceleratorEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Input.RightTappedRoutedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Input.RightTappedRoutedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Input.TappedRoutedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Input.TappedRoutedEventArgs)e).Handled = true,
            [typeof(global::Microsoft.UI.Xaml.Navigation.NavigationFailedEventArgs)] = static e => ((global::Microsoft.UI.Xaml.Navigation.NavigationFailedEventArgs)e).Handled = true,
            [typeof(global::System.ComponentModel.HandledEventArgs)] = static e => ((global::System.ComponentModel.HandledEventArgs)e).Handled = true,
        });

    /// <summary>
    /// Gets the event args types that <see cref="TrySetHandled"/> marks handled.
    /// </summary>
    public static IReadOnlyCollection<Type> Types => Setters.Keys;

    /// <summary>
    /// Sets <c>Handled</c> of the event args to <see langword="true"/>, when they have it.
    /// </summary>
    /// <param name="eventArgs">The event args.</param>
    /// <returns><see langword="true"/> when the event args have <c>Handled</c>; otherwise <see langword="false"/>.</returns>
    public static bool TrySetHandled(object? eventArgs)
    {
        for (var type = eventArgs?.GetType(); type is not null; type = type.BaseType)
        {
            if (Setters.TryGetValue(type, out var setHandled))
            {
                setHandled(eventArgs!);
                return true;
            }
        }

        return false;
    }
}