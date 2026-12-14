namespace Atc.XamlToolkit.Mvvm;

/// <summary>
/// A view model that can ask the view that shows it, usually a window, to close.
/// </summary>
/// <remarks>
/// The view listens to <see cref="CloseRequested"/>; <c>WindowCloser</c> does that for a window: in
/// WPF and Avalonia the attached property <c>WindowCloser.Source</c>, in WinUI
/// <c>WindowCloser.Attach</c> in the window's code-behind. <see cref="ViewModelDialogBase"/> implements it.
/// </remarks>
public interface IRequestClose
{
    /// <summary>
    /// Occurs when the view model asks its view to close.
    /// </summary>
    event EventHandler<CloseRequestedEventArgs>? CloseRequested;
}