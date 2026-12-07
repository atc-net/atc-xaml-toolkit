namespace Atc.XamlToolkit.Mvvm;

/// <summary>
/// A view model that can ask the view that shows it, usually a window, to close.
/// </summary>
/// <remarks>
/// The view listens to <see cref="CloseRequested"/>; in WPF, <c>WindowCloser.Source</c> does that
/// for any <c>Window</c>. <see cref="ViewModelDialogBase"/> implements it.
/// </remarks>
public interface IRequestClose
{
    /// <summary>
    /// Occurs when the view model asks its view to close.
    /// </summary>
    event EventHandler<CloseRequestedEventArgs>? CloseRequested;
}