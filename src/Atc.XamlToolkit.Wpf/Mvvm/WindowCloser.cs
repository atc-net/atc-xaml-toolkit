namespace Atc.XamlToolkit.Mvvm;

/// <summary>
/// Closes a <see cref="Window"/> when its view model asks for it through <see cref="IRequestClose"/>.
/// </summary>
/// <remarks>
/// <para>
/// Set it on the window, usually bound to the window's own view model:
/// <c>&lt;Window mvvm:WindowCloser.Source="{Binding}"&gt;</c>, with
/// <c>xmlns:mvvm="clr-namespace:Atc.XamlToolkit.Mvvm;assembly=Atc.XamlToolkit.Wpf"</c>.
/// </para>
/// <para>
/// On a request the window closes. A window shown with <see cref="Window.ShowDialog"/> gets the
/// request's <see cref="CloseRequestedEventArgs.DialogResult"/>, which <c>ShowDialog</c> returns; a
/// window shown with <see cref="Window.Show"/> just closes. A request from another thread is handled
/// on the window's thread. A request while the window is closing waits until the close is over: if
/// the close was cancelled, the window closes then; if the window closed, the request is dropped. A
/// request after the window closed is ignored.
/// </para>
/// <para>
/// The window stops listening when <c>Source</c> changes and when the window closes, so a view model
/// that lives longer than its window does not keep the window alive.
/// </para>
/// </remarks>
public static class WindowCloser
{
    /// <summary>
    /// Identifies the <c>Source</c> attached property: the view model whose requests close the window.
    /// </summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.RegisterAttached(
        "Source",
        typeof(IRequestClose),
        typeof(WindowCloser),
        new PropertyMetadata(defaultValue: null, OnSourceChanged));

    private static readonly DependencyProperty SubscriptionProperty = DependencyProperty.RegisterAttached(
        "Subscription",
        typeof(Subscription),
        typeof(WindowCloser),
        new PropertyMetadata(defaultValue: null));

    /// <summary>
    /// Gets the view model whose requests close the window.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <returns>The view model, or <see langword="null"/>.</returns>
    [AttachedPropertyBrowsableForType(typeof(Window))]
    public static IRequestClose? GetSource(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        return (IRequestClose?)window.GetValue(SourceProperty);
    }

    /// <summary>
    /// Sets the view model whose requests close the window.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <param name="value">The view model, or <see langword="null"/> to stop listening.</param>
    public static void SetSource(
        Window window,
        IRequestClose? value)
    {
        ArgumentNullException.ThrowIfNull(window);

        window.SetValue(SourceProperty, value);
    }

    private static void OnSourceChanged(
        DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        if (d is not Window window)
        {
            return;
        }

        var current = (Subscription?)window.GetValue(SubscriptionProperty);
        if (current is { IsWindowClosed: true })
        {
            return;
        }

        current?.Unsubscribe();

        var subscription = e.NewValue is IRequestClose source
            ? new Subscription(window, source)
            : null;

        window.SetValue(SubscriptionProperty, subscription);
    }

    private sealed class Subscription
    {
        private readonly Window window;
        private readonly IRequestClose source;
        private bool isWindowClosing;
        private bool isUnsubscribed;

        public Subscription(
            Window window,
            IRequestClose source)
        {
            this.window = window;
            this.source = source;

            source.CloseRequested += OnCloseRequested;
            window.Closing += OnWindowClosing;
            window.Closed += OnWindowClosed;
        }

        public bool IsWindowClosed { get; private set; }

        public void Unsubscribe()
        {
            // A request queued from another thread before this must not close the window.
            isUnsubscribed = true;
            source.CloseRequested -= OnCloseRequested;
            window.Closing -= OnWindowClosing;
            window.Closed -= OnWindowClosed;
        }

        private void OnCloseRequested(
            object? sender,
            CloseRequestedEventArgs e)
        {
            if (window.Dispatcher.CheckAccess())
            {
                Close(e.DialogResult);
            }
            else
            {
                _ = window.Dispatcher.BeginInvoke(() => Close(e.DialogResult));
            }
        }

        private void Close(bool? dialogResult)
        {
            if (isUnsubscribed || IsWindowClosed)
            {
                return;
            }

            if (isWindowClosing)
            {
                CloseAfterTheClosing(dialogResult);
                return;
            }

            CloseWindow(dialogResult);
        }

        // The close under way can still be cancelled, after which the window stays open. The request
        // is tried again behind the reset that OnWindowClosing queued: by then the window has either
        // closed, and the request is dropped, or stayed open, and it is closed now.
        private void CloseAfterTheClosing(bool? dialogResult)
            => _ = window.Dispatcher.BeginInvoke(() =>
            {
                if (isUnsubscribed || IsWindowClosed)
                {
                    return;
                }

                if (isWindowClosing)
                {
                    CloseAfterTheClosing(dialogResult);
                    return;
                }

                try
                {
                    CloseWindow(dialogResult);
                }
                catch (InvalidOperationException)
                {
                    // A Closing handler that runs a message loop (a message box, for example) runs
                    // this before the close is over, and WPF refuses Close while a window is closing,
                    // so the request is dropped. This also hides such an exception thrown by a
                    // Closing handler during this close; WPF closes the window then anyway.
                }
            });

        private void CloseWindow(bool? dialogResult)
        {
            if (dialogResult is not null && TrySetDialogResult(dialogResult))
            {
                return;
            }

            window.Close();
        }

        // Setting DialogResult closes a window shown with ShowDialog; for a window shown with Show
        // it throws, and the window is closed with Close instead.
        private bool TrySetDialogResult(bool? dialogResult)
        {
            try
            {
                if (window.DialogResult == dialogResult)
                {
                    return false;
                }

                window.DialogResult = dialogResult;
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        // Closing can be cancelled by a later handler, so the flag is cleared once the closing
        // has been handled; a window that did close raises Closed first.
        private void OnWindowClosing(
            object? sender,
            CancelEventArgs e)
        {
            isWindowClosing = true;
            _ = window.Dispatcher.BeginInvoke(() => isWindowClosing = false);
        }

        private void OnWindowClosed(
            object? sender,
            EventArgs e)
        {
            IsWindowClosed = true;
            Unsubscribe();
        }
    }
}