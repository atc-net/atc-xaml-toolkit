namespace Atc.XamlToolkit.Wpf.Tests.XUnitTestTypes;

/// <summary>
/// Runs everything inline, like InlineUiDispatcher, and counts the calls.
/// </summary>
internal sealed class RecordingUiDispatcher : IUiDispatcher
{
    private readonly InlineUiDispatcher inline = new();

    public int InvokeCount { get; private set; }

    public int InvokeAsyncCount { get; private set; }

    public bool CheckAccess()
        => inline.CheckAccess();

    public void Invoke(
        Action action,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal)
    {
        InvokeCount++;
        inline.Invoke(action, priority);
    }

    public T Invoke<T>(
        Func<T> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal)
    {
        InvokeCount++;
        return inline.Invoke(func, priority);
    }

    public Task InvokeAsync(
        Action action,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default)
    {
        InvokeAsyncCount++;
        return inline.InvokeAsync(action, priority, cancellationToken);
    }

    public Task<T> InvokeAsync<T>(
        Func<T> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default)
    {
        InvokeAsyncCount++;
        return inline.InvokeAsync(func, priority, cancellationToken);
    }

    public Task InvokeAsync(
        Func<Task> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default)
    {
        InvokeAsyncCount++;
        return inline.InvokeAsync(func, priority, cancellationToken);
    }

    public Task<T> InvokeAsync<T>(
        Func<Task<T>> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default)
    {
        InvokeAsyncCount++;
        return inline.InvokeAsync(func, priority, cancellationToken);
    }

    public void Post(
        Action action,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal)
        => inline.Post(action, priority);

    public void Post(
        Func<Task> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal)
        => inline.Post(func, priority);
}