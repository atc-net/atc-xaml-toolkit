namespace Atc.XamlToolkit.Mvvm;

/// <summary>
/// Closes a <see cref="Window"/> when its view model asks for it through <see cref="IRequestClose"/>.
/// </summary>
/// <remarks>
/// <para>
/// Set it on the window, usually bound to the window's own view model:
/// <c>&lt;Window mvvm:WindowCloser.Source="{Binding}"&gt;</c>, with
/// <c>xmlns:mvvm="using:Atc.XamlToolkit.Mvvm"</c>.
/// </para>
/// <para>
/// On a request the window closes with the request's <see cref="CloseRequestedEventArgs.DialogResult"/>,
/// which <see cref="Window.ShowDialog{TResult}(Window)"/> returns; a window shown with
/// <see cref="Window.Show()"/> just closes. The close runs on the UI thread, after the work queued before
/// it, also for a request from another thread. A request before the window is shown is carried out once
/// the window has opened. A request from a <c>Closing</c> handler is carried out after that close: if
/// the close was cancelled, the window closes then, with the request's result; if it went ahead, the
/// request is dropped, and a dialog returns the result of that close. A request after the window closed
/// is ignored.
/// </para>
/// <para>
/// A <c>Closing</c> handler that cancels every close must not request one too: the window would try to
/// close again and again. A <c>Closing</c> handler that runs the dispatcher itself lets a request close
/// the window inside that close; Avalonia then raises <c>Closing</c> again.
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
    public static readonly AttachedProperty<IRequestClose?> SourceProperty =
        AvaloniaProperty.RegisterAttached<Window, IRequestClose?>("Source", typeof(WindowCloser));

    private static readonly ConditionalWeakTable<Window, Subscription> Subscriptions = new();

    static WindowCloser()
    {
        SourceProperty.Changed.AddClassHandler<Window>(OnSourceChanged);
    }

    /// <summary>
    /// Gets the view model whose requests close the window.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <returns>The view model, or <see langword="null"/>.</returns>
    public static IRequestClose? GetSource(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        return window.GetValue(SourceProperty);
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
        Window window,
        AvaloniaPropertyChangedEventArgs e)
    {
        if (Subscriptions.TryGetValue(window, out var current))
        {
            if (current.IsWindowClosed)
            {
                return;
            }

            current.Unsubscribe();
            Subscriptions.Remove(window);
        }

        if (e.NewValue is IRequestClose source)
        {
            Subscriptions.Add(window, new Subscription(window, source));
        }
    }

    private sealed class Subscription
    {
        private readonly Window window;
        private readonly IRequestClose source;
        private bool hasOpened;
        private bool isUnsubscribed;
        private bool isWaitingForOpened;
        private bool? dialogResultWhenOpened;

        public Subscription(
            Window window,
            IRequestClose source)
        {
            this.window = window;
            this.source = source;

            // A window that has been shown is visible, or loaded when it was hidden again.
            hasOpened = window.IsVisible || window.IsLoaded;

            source.CloseRequested += OnCloseRequested;
            window.Opened += OnWindowOpened;
            window.Closed += OnWindowClosed;
        }

        public bool IsWindowClosed { get; private set; }

        public void Unsubscribe()
        {
            // A request queued before this must not close the window.
            isUnsubscribed = true;
            source.CloseRequested -= OnCloseRequested;
            window.Opened -= OnWindowOpened;
            window.Closed -= OnWindowClosed;
        }

        /// <summary>
        /// Always queued, also on the UI thread: Avalonia raises Closing again for a close made inside a
        /// Closing handler, and closes the window even when the outer close is then cancelled. Queued, the
        /// request runs after that close, when the window has either closed or stayed open.
        /// </summary>
        private void OnCloseRequested(
            object? sender,
            CloseRequestedEventArgs e)
        {
            var dialogResult = e.DialogResult;
            Dispatcher.UIThread.Post(() => Close(dialogResult), DispatcherPriority.Background);
        }

        private void Close(bool? dialogResult)
        {
            if (isUnsubscribed || IsWindowClosed)
            {
                return;
            }

            // A window closed before it is shown cannot be shown any more, so the request waits for
            // Opened. The last request before that wins.
            if (!hasOpened)
            {
                dialogResultWhenOpened = dialogResult;
                isWaitingForOpened = true;
                return;
            }

            // Always with the request's result: a close that was cancelled leaves its result on the
            // window, and a later Close() would return that one.
            window.Close(dialogResult);
        }

        private void OnWindowOpened(
            object? sender,
            EventArgs e)
        {
            hasOpened = true;

            if (!isWaitingForOpened)
            {
                return;
            }

            isWaitingForOpened = false;
            var dialogResult = dialogResultWhenOpened;
            Dispatcher.UIThread.Post(() => Close(dialogResult), DispatcherPriority.Background);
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