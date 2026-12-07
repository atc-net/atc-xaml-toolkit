namespace Atc.XamlToolkit.Threading;

/// <summary>
/// Runs work on the UI thread, so a view model can update bound properties and collections from
/// any thread without referring to a platform's dispatcher.
/// </summary>
/// <remarks>
/// <para>
/// Each platform package has an implementation (<c>WpfUiDispatcher</c>, <c>WinUiDispatcher</c>,
/// <c>AvaloniaUiDispatcher</c>); <see cref="InlineUiDispatcher"/> runs everything on the calling
/// thread, for unit tests. All follow the same rules:
/// </para>
/// <list type="bullet">
/// <item><description>On the UI thread, <c>Invoke</c> and <c>InvokeAsync</c> run the work before they return.</description></item>
/// <item><description>From another thread the work is queued; <c>Invoke</c> waits for it, the task of <c>InvokeAsync</c> completes when it ran.</description></item>
/// <item><description>Without a UI (unit tests, after shutdown) the work runs on the calling thread instead of failing. Work queued with <c>Invoke</c> or <c>InvokeAsync</c> when the UI shut down still runs once; work queued with <c>Post</c> may be dropped.</description></item>
/// <item><description>A token cancelled before the work started cancels the task and the work does not run; work that started runs to the end.</description></item>
/// <item><description><c>Invoke</c> throws the work's exception; the task of <c>InvokeAsync</c> carries it instead of throwing.</description></item>
/// <item><description><c>Post</c> queues the work even on the UI thread and does not wait. Its exceptions go to the <c>IErrorHandler</c> given to the constructor, or else to the platform's unhandled-exception handling.</description></item>
/// </list>
/// </remarks>
public interface IUiDispatcher
{
    /// <summary>
    /// Determines whether the calling thread can update the UI directly.
    /// </summary>
    /// <returns><see langword="true"/> on the UI thread, or when there is no UI (<c>WinUiDispatcher</c>: only on the UI thread).</returns>
    bool CheckAccess();

    /// <summary>
    /// Runs the action on the UI thread and waits for it.
    /// </summary>
    /// <param name="action">The work.</param>
    /// <param name="priority">The priority when the work is queued.</param>
    void Invoke(
        Action action,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal);

    /// <summary>
    /// Runs the function on the UI thread, waits for it and returns its result.
    /// </summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="func">The work.</param>
    /// <param name="priority">The priority when the work is queued.</param>
    /// <returns>The function's result.</returns>
    T Invoke<T>(
        Func<T> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal);

    /// <summary>
    /// Runs the action on the UI thread.
    /// </summary>
    /// <param name="action">The work.</param>
    /// <param name="priority">The priority when the work is queued.</param>
    /// <param name="cancellationToken">Cancels the work if it has not started.</param>
    /// <returns>A task that completes when the action ran, and carries its exception.</returns>
    Task InvokeAsync(
        Action action,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Runs the function on the UI thread.
    /// </summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="func">The work.</param>
    /// <param name="priority">The priority when the work is queued.</param>
    /// <param name="cancellationToken">Cancels the work if it has not started.</param>
    /// <returns>A task with the function's result, or its exception.</returns>
    Task<T> InvokeAsync<T>(
        Func<T> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts the asynchronous function on the UI thread.
    /// </summary>
    /// <param name="func">The work.</param>
    /// <param name="priority">The priority when the work is queued.</param>
    /// <param name="cancellationToken">Cancels the work if it has not started.</param>
    /// <returns>A task that completes when the task the function returned completed.</returns>
    Task InvokeAsync(
        Func<Task> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts the asynchronous function on the UI thread.
    /// </summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="func">The work.</param>
    /// <param name="priority">The priority when the work is queued.</param>
    /// <param name="cancellationToken">Cancels the work if it has not started.</param>
    /// <returns>The result of the task the function returned.</returns>
    Task<T> InvokeAsync<T>(
        Func<Task<T>> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Queues the action on the UI thread without waiting for it.
    /// </summary>
    /// <param name="action">The work.</param>
    /// <param name="priority">The priority of the queued work.</param>
    void Post(
        Action action,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal);

    /// <summary>
    /// Queues the asynchronous function on the UI thread without waiting for it. An exception after
    /// an <c>await</c> in it is reported like one before.
    /// </summary>
    /// <param name="func">The work.</param>
    /// <param name="priority">The priority of the queued work.</param>
    void Post(
        Func<Task> func,
        UiDispatcherPriority priority = UiDispatcherPriority.Normal);
}