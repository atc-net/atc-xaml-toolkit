namespace Atc.XamlToolkit.Threading;

/// <summary>
/// The priority at which an <see cref="IUiDispatcher"/> runs work it queues on the UI thread.
/// </summary>
/// <remarks>
/// Each platform maps it to its own priority: WPF and Avalonia to <c>Background</c>, <c>Normal</c>
/// and <c>Send</c>; WinUI to <c>DispatcherQueuePriority.Low</c>, <c>Normal</c> and <c>High</c>.
/// Work that runs at once, because the caller is on the UI thread or there is no UI, ignores it.
/// </remarks>
public enum UiDispatcherPriority
{
    /// <summary>
    /// After input and rendering, for work that can wait.
    /// </summary>
    Low,

    /// <summary>
    /// The normal priority.
    /// </summary>
    Normal,

    /// <summary>
    /// Before other queued work.
    /// </summary>
    High,
}