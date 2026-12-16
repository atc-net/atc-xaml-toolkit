namespace Atc.XamlToolkit.Mvvm;

/// <summary>
/// Closes a <see cref="Window"/> when its view model asks for it through <see cref="IRequestClose"/>.
/// </summary>
/// <remarks>
/// <para>
/// A WinUI <see cref="Window"/> is not a <see cref="DependencyObject"/>, so it cannot carry an attached property;
/// attach the closer in the window's code-behind instead, on the UI thread:
/// <c>WindowCloser.Attach(this, viewModel);</c>
/// </para>
/// <para>
/// On a request the window closes. A WinUI window has no dialog result, so the request's
/// <see cref="CloseRequestedEventArgs.DialogResult"/> is not used by the window; a
/// <see cref="ViewModelDialogBase"/> keeps it in its own <c>DialogResult</c>. The close runs on the window's
/// <see cref="Window.DispatcherQueue"/>, after the work queued before it, also for a request from another
/// thread. A request before the window is activated for the first time is carried out once it is. A request
/// after the window closed is ignored.
/// </para>
/// <para>
/// The closer stops listening when the window closes, so a view model that lives longer than its window does
/// not keep the window alive, and when the returned object is disposed. A <c>Closed</c> handler that keeps the
/// window open by setting <see cref="WindowEventArgs.Handled"/> after the closer's handler has run leaves the
/// window without the closer: attach the closer after such a handler.
/// </para>
/// </remarks>
public static class WindowCloser
{
    /// <summary>
    /// Closes the window when the view model asks for it, until the window closes or the returned object is
    /// disposed.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <param name="source">The view model whose requests close the window.</param>
    /// <returns>An object that stops the closer when it is disposed.</returns>
    public static IDisposable Attach(
        Window window,
        IRequestClose source)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(source);

        return new Subscription(window, source);
    }

    private sealed class Subscription : IDisposable
    {
        private readonly Window window;
        private readonly IRequestClose source;
        private readonly DispatcherQueue dispatcherQueue;
        private bool hasActivated;
        private bool isStopped;
        private bool isWaitingForActivated;

        public Subscription(
            Window window,
            IRequestClose source)
        {
            this.window = window;
            this.source = source;
            dispatcherQueue = window.DispatcherQueue;

            // A visible window has been activated; one that is not is closed when it first is.
            hasActivated = window.AppWindow?.IsVisible == true;

            source.CloseRequested += OnCloseRequested;
            window.Activated += OnWindowActivated;
            window.Closed += OnWindowClosed;
        }

        public void Dispose()
        {
            if (dispatcherQueue.HasThreadAccess)
            {
                Stop();
            }
            else
            {
                dispatcherQueue.TryEnqueue(Stop);
            }
        }

        private void Stop()
        {
            if (isStopped)
            {
                return;
            }

            // A request queued before this must not close the window.
            isStopped = true;
            source.CloseRequested -= OnCloseRequested;
            window.Activated -= OnWindowActivated;
            window.Closed -= OnWindowClosed;
        }

        /// <summary>
        /// Always queued, also on the UI thread, so the window does not close inside a Closed handler or any
        /// other code that is running on it.
        /// </summary>
        private void OnCloseRequested(
            object? sender,
            CloseRequestedEventArgs e)
            => dispatcherQueue.TryEnqueue(Close);

        private void Close()
        {
            if (isStopped)
            {
                return;
            }

            if (!hasActivated)
            {
                isWaitingForActivated = true;
                return;
            }

            window.Close();
        }

        private void OnWindowActivated(
            object sender,
            WindowActivatedEventArgs args)
        {
            hasActivated = true;

            if (!isWaitingForActivated)
            {
                return;
            }

            isWaitingForActivated = false;
            dispatcherQueue.TryEnqueue(Close);
        }

        /// <summary>
        /// A handler before this one can keep the window open by setting Handled.
        /// </summary>
        private void OnWindowClosed(
            object sender,
            WindowEventArgs args)
        {
            if (!args.Handled)
            {
                Stop();
            }
        }
    }
}