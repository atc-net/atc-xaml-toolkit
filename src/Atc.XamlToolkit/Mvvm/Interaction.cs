namespace Atc.XamlToolkit.Mvvm;

/// <summary>
/// A question a view model asks its view, and awaits the answer to: confirm a delete, pick a file, show a dialog.
/// The view model owns it and calls <see cref="HandleAsync"/>; the view registers the handler that answers.
/// </summary>
/// <typeparam name="TInput">The type of the question, such as the text of a confirmation or a dialog's view model.</typeparam>
/// <typeparam name="TOutput">The type of the answer.</typeparam>
/// <remarks>
/// <para>
/// The newest registration answers; disposing it gives the turn back to the one registered before it. So a view
/// that is created again registers its handler before the old view disposes its own, and a dialog can take over
/// an interaction while it is open.
/// </para>
/// <para>
/// A handler registered on a thread with a <see cref="SynchronizationContext"/>, such as a UI thread, runs on that
/// thread: at once when <see cref="HandleAsync"/> is called there, else through the context, so a view model can
/// ask from a background thread. A handler registered without one, as in a unit test, runs on the calling thread.
/// </para>
/// <para>
/// A registration keeps its handler, and through it the view, alive as long as the view model: dispose it when the
/// view unloads or closes.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// public Interaction&lt;string, bool&gt; ConfirmDelete { get; } = new();
///
/// [RelayCommand]
/// private async Task DeleteAsync()
/// {
///     if (await ConfirmDelete.HandleAsync($"Delete {Name}?"))
///     {
///         // delete
///     }
/// }
///
/// // In the view, when it loads (dispose the registration when it unloads):
/// registration = viewModel.ConfirmDelete.RegisterHandler(
///     question => MessageBox.Show(question, "Delete", MessageBoxButton.YesNo) == MessageBoxResult.Yes);
/// </code>
/// </example>
public sealed class Interaction<TInput, TOutput>
{
    private readonly Lock registrationsLock = new();
    private readonly List<Registration> registrations = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="Interaction{TInput, TOutput}"/> class.
    /// </summary>
    /// <param name="name">
    /// The name of the interaction, for the message of <see cref="UnhandledInteractionException"/>. Left out, it is
    /// the name of the property or field whose initializer creates the interaction.
    /// </param>
    public Interaction([CallerMemberName] string? name = null)
    {
        Name = name is ".ctor" or ".cctor"
            ? null
            : name;
    }

    /// <summary>
    /// Gets the name of the interaction: the one given to the constructor, else the name of the property or field
    /// whose initializer creates it, else <see langword="null"/>.
    /// </summary>
    public string? Name { get; }

    /// <summary>
    /// Gets a value indicating whether a handler is registered, so that <see cref="HandleAsync"/> gets an answer.
    /// </summary>
    public bool HasHandler
    {
        get
        {
            lock (registrationsLock)
            {
                return registrations.Count > 0;
            }
        }
    }

    /// <summary>
    /// Registers a handler that answers the interaction until the registration is disposed.
    /// </summary>
    /// <param name="handler">
    /// Answers a question. It gets the cancellation token given to <see cref="HandleAsync"/>.
    /// </param>
    /// <returns>The registration: dispose it to remove the handler.</returns>
    public IDisposable RegisterHandler(
        Func<TInput, CancellationToken, Task<TOutput>> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        var registration = new Registration(this, handler);

        lock (registrationsLock)
        {
            registrations.Add(registration);
        }

        return registration;
    }

    /// <summary>
    /// Registers a handler that answers the interaction until the registration is disposed.
    /// </summary>
    /// <param name="handler">Answers a question.</param>
    /// <returns>The registration: dispose it to remove the handler.</returns>
    public IDisposable RegisterHandler(Func<TInput, Task<TOutput>> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        return RegisterHandler((input, _) => handler(input));
    }

    /// <summary>
    /// Registers a handler that answers the interaction until the registration is disposed.
    /// </summary>
    /// <param name="handler">Answers a question.</param>
    /// <returns>The registration: dispose it to remove the handler.</returns>
    public IDisposable RegisterHandler(Func<TInput, TOutput> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        return RegisterHandler((input, _) => Task.FromResult(handler(input)));
    }

    /// <summary>
    /// Asks the question, and returns the answer of the newest handler.
    /// </summary>
    /// <param name="input">The question.</param>
    /// <param name="cancellationToken">Passed to the handler; cancelled before the handler runs, it cancels the request.</param>
    /// <returns>The handler's answer.</returns>
    /// <exception cref="UnhandledInteractionException">No handler is registered.</exception>
    public Task<TOutput> HandleAsync(
        TInput input,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<TOutput>(cancellationToken);
        }

        Registration? registration;

        lock (registrationsLock)
        {
            registration = registrations.Count > 0
                ? registrations[^1]
                : null;
        }

        if (registration is null)
        {
            return Task.FromException<TOutput>(new UnhandledInteractionException(Name, typeof(TInput), typeof(TOutput)));
        }

        if (registration.Scheduler is null ||
            registration.ThreadId == Environment.CurrentManagedThreadId)
        {
            return InvokeAsync(registration.Handler, input, cancellationToken);
        }

        return Task.Factory
            .StartNew(
                () => InvokeAsync(registration.Handler, input, cancellationToken),
                cancellationToken,
                TaskCreationOptions.DenyChildAttach,
                registration.Scheduler)
            .Unwrap();
    }

    /// <summary>
    /// Async so that a handler that throws before it returns a task gives a faulted task, as one that throws later.
    /// </summary>
    [SuppressMessage("AsyncFixer", "AsyncFixer01:Unnecessary async/await usage", Justification = "The await turns an exception the handler throws before it returns a task into a faulted task.")]
    private static async Task<TOutput> InvokeAsync(
        Func<TInput, CancellationToken, Task<TOutput>> handler,
        TInput input,
        CancellationToken cancellationToken)
        => await (handler(input, cancellationToken) ?? throw new InvalidOperationException("The handler of the interaction returned no task."))
            .ConfigureAwait(false);

    private void Remove(Registration registration)
    {
        lock (registrationsLock)
        {
            registrations.Remove(registration);
        }
    }

    private sealed class Registration : IDisposable
    {
        private Interaction<TInput, TOutput>? owner;

        public Registration(
            Interaction<TInput, TOutput> owner,
            Func<TInput, CancellationToken, Task<TOutput>> handler)
        {
            this.owner = owner;
            Handler = handler;
            ThreadId = Environment.CurrentManagedThreadId;
            Scheduler = SynchronizationContext.Current is null
                ? null
                : TaskScheduler.FromCurrentSynchronizationContext();
        }

        public Func<TInput, CancellationToken, Task<TOutput>> Handler { get; }

        public TaskScheduler? Scheduler { get; }

        public int ThreadId { get; }

        public void Dispose()
            => Interlocked.Exchange(ref owner, value: null)?.Remove(this);
    }
}