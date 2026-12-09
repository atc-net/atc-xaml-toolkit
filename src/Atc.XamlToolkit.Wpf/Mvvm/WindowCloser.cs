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
/// on the window's thread. A request before the window is shown is carried out once the window has
/// loaded. A request while the window is closing waits until the close is over: if the close is
/// cancelled, the window closes then; if it goes ahead, a dialog returns the request's result. A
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
        private bool isWaitingForLoaded;
        private bool? dialogResultWhenLoaded;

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
            window.Loaded -= OnWindowLoaded;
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

            if (new WindowInteropHelper(window).Handle == nint.Zero)
            {
                CloseWhenLoaded(dialogResult);
                return;
            }

            // The flag is set when this closer's Closing handler has run; a Closing handler that runs
            // before it is only seen by asking WPF.
            if (IsClosing())
            {
                KeepDialogResultWhileClosing(dialogResult);
                CloseAfterTheClosing(dialogResult);
                return;
            }

            if (isWindowClosing)
            {
                CloseAfterTheClosing(dialogResult);
                return;
            }

            CloseWindow(dialogResult);
        }

        // While WPF closes a window, setting DialogResult stores the value and does not close again,
        // so a dialog whose close goes ahead returns the request's result. A cancelled close clears it.
        private void KeepDialogResultWhileClosing(bool? dialogResult)
        {
            if (dialogResult is not null && IsShownAsDialog())
            {
                window.DialogResult = dialogResult;
            }
        }

        // Closing a window that has not been shown disposes it, and showing it would then throw, so
        // the request is carried out once the window is loaded. The last request before that wins.
        private void CloseWhenLoaded(bool? dialogResult)
        {
            dialogResultWhenLoaded = dialogResult;

            if (isWaitingForLoaded)
            {
                return;
            }

            isWaitingForLoaded = true;
            window.Loaded += OnWindowLoaded;
        }

        private void OnWindowLoaded(
            object sender,
            RoutedEventArgs e)
        {
            window.Loaded -= OnWindowLoaded;
            isWaitingForLoaded = false;
            var dialogResult = dialogResultWhenLoaded;
            _ = window.Dispatcher.BeginInvoke(() => Close(dialogResult));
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

                // Still closing: a Closing handler runs a message loop (a message box, for example)
                // that runs this before the close is over. The request is dropped.
                if (IsClosing())
                {
                    KeepDialogResultWhileClosing(dialogResult);
                    return;
                }

                CloseWindow(dialogResult);
            });

        private void CloseWindow(bool? dialogResult)
        {
            if (dialogResult is not null && TrySetDialogResult(dialogResult))
            {
                return;
            }

            window.Close();
        }

        // Setting DialogResult closes a window shown with ShowDialog; a window shown with Show is
        // closed with Close instead. An exception from a Closing handler reaches the caller.
        private bool TrySetDialogResult(bool? dialogResult)
        {
            if (!IsShownAsDialog() || window.DialogResult == dialogResult)
            {
                return false;
            }

            window.DialogResult = dialogResult;
            return true;
        }

        // Setting DialogResult to the value it has changes nothing on a window shown with ShowDialog,
        // and throws on any other window, before a Closing handler could run.
        private bool IsShownAsDialog()
        {
            var current = window.DialogResult;

            try
            {
                window.DialogResult = current;
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        }

        // WPF refuses to close a window while it is closing, and checks that whenever the Visibility
        // of the window is coerced to Visible. Coercing it again changes nothing and runs no Closing
        // handler, so this tells whether WPF is closing the window, whatever order the Closing
        // handlers run in. A window that is not visible is not checked.
        private bool IsClosing()
        {
            // The coerce also refuses a maximized window with ShowActivated false, and a transparent
            // window with a WindowStyle; WPF cannot be asked about such a window.
            if ((window.WindowState == WindowState.Maximized && !window.ShowActivated) ||
                (window.AllowsTransparency && window.WindowStyle != WindowStyle.None))
            {
                return false;
            }

            try
            {
                window.CoerceValue(UIElement.VisibilityProperty);
                return false;
            }
            catch (InvalidOperationException)
            {
                return true;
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