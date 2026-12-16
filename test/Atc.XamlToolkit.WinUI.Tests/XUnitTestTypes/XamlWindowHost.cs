namespace Atc.XamlToolkit.WinUI.Tests.XUnitTestTypes;

/// <summary>
/// A WinUI window on the shared UI thread, for tests that need XAML: controls, behaviors, layout,
/// focus and key input.
/// </summary>
/// <remarks>
/// The window opens on the desktop while the test runs, and can take the foreground. Keys are
/// posted to the window, never sent as input, so they cannot reach another program. The tests run
/// one after another, so the window with the keyboard focus on the UI thread is this one.
/// </remarks>
internal sealed class XamlWindowHost : IDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly XamlUiThread ui;
    private bool disposed;

    public XamlWindowHost(XamlUiThread ui)
    {
        this.ui = ui;
        Window = ui.Run(() => new Window());
    }

    public Window Window { get; }

    public T Run<T>(Func<T> func)
        => ui.Run(func);

    public void Run(Action action)
        => ui.Run(() =>
        {
            action();
            return true;
        });

    /// <summary>
    /// Shows the content in the window and waits until it is loaded.
    /// </summary>
    /// <param name="content">The element shown as the content of the window.</param>
    /// <returns>A <see cref="Task"/> that completes when the content is loaded.</returns>
    public Task ShowAsync(FrameworkElement content)
    {
        var loaded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        Run(() =>
        {
            content.Loaded += (_, _) => loaded.TrySetResult();
            Window.Content = content;
            Window.Activate();
        });

        return loaded.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Waits until the condition, checked on the UI thread, is true. Returns false when it is
    /// still false after the timeout.
    /// </summary>
    /// <param name="condition">The condition to check on the UI thread.</param>
    /// <returns>A task that gives true when the condition became true; false when it timed out.</returns>
    public async Task<bool> WaitUntilAsync(Func<bool> condition)
    {
        var stopwatch = Stopwatch.StartNew();

        while (!Run(condition))
        {
            if (stopwatch.Elapsed > Timeout)
            {
                return false;
            }

            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        return true;
    }

    /// <summary>
    /// Waits until the work queued on the UI thread so far has run.
    /// </summary>
    /// <returns>A <see cref="Task"/> that completes when the queued work has run.</returns>
    public Task WaitForQueuedWorkAsync()
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Run(() => ui.Queue.TryEnqueue(DispatcherQueuePriority.Low, done.SetResult));
        return done.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Presses and releases the key in the window, and waits until the window has handled both.
    /// The key goes to the element that has the focus.
    /// </summary>
    /// <param name="key">The key to press and release.</param>
    /// <returns>A <see cref="Task"/> that completes when the window has handled the key up.</returns>
    public async Task PressKeyAsync(Windows.System.VirtualKey key)
    {
        var released = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var onKeyUp = new KeyEventHandler((_, e) =>
        {
            if (e.Key == key)
            {
                released.TrySetResult();
            }
        });

        var target = Run(() =>
        {
            Window.Content.AddHandler(UIElement.KeyUpEvent, onKeyUp, handledEventsToo: true);

            // The part of the window that has the keyboard focus, as for real input
            var focused = NativeMethods.GetFocus();
            return focused != 0
                ? focused
                : WinRT.Interop.WindowNative.GetWindowHandle(Window);
        });

        try
        {
            // Repeat count 1; a key up also has the previous key state and transition state bits
            Assert.True(NativeMethods.PostMessage(target, NativeMethods.WmKeyDown, (nint)key, 1));
            Assert.True(NativeMethods.PostMessage(target, NativeMethods.WmKeyUp, (nint)key, unchecked((nint)0xC0000001)));
            await released.Task.WaitAsync(Timeout, TestContext.Current.CancellationToken);
        }
        finally
        {
            Run(() => Window.Content.RemoveHandler(UIElement.KeyUpEvent, onKeyUp));
        }
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        Run(Window.Close);
    }
}