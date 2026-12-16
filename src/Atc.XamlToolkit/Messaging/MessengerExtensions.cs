namespace Atc.XamlToolkit.Messaging;

/// <summary>
/// Sugar over <see cref="IMessenger"/> for the <see cref="IRecipient{TMessage}"/> pattern. Register
/// a recipient by passing <c>this</c> instead of a lambda. The underlying weak-action plumbing is
/// unchanged, so lifetime semantics (recipient may be GC'd unless <c>keepTargetAlive: true</c>) are
/// identical to the lambda-based <c>Register</c> overloads.
/// </summary>
public static class MessengerExtensions
{
    /// <summary>
    /// Registers a recipient for messages of type <typeparamref name="TMessage"/>.
    /// </summary>
    /// <typeparam name="TMessage">The type of message the recipient handles.</typeparam>
    /// <param name="messenger">The messenger.</param>
    /// <param name="recipient">The recipient. Its <see cref="IRecipient{TMessage}.Receive"/> method is invoked when a matching message is sent.</param>
    /// <param name="keepTargetAlive">If <see langword="true"/>, prevents the recipient from being garbage-collected for the duration of the registration.</param>
    public static void Register<TMessage>(
        this IMessenger messenger,
        IRecipient<TMessage> recipient,
        bool keepTargetAlive = false)
    {
        ArgumentNullException.ThrowIfNull(messenger);
        ArgumentNullException.ThrowIfNull(recipient);

        messenger.Register<TMessage>(recipient, recipient.Receive, keepTargetAlive);
    }

    /// <summary>
    /// Registers a recipient for messages of type <typeparamref name="TMessage"/> on a specific token channel.
    /// </summary>
    /// <typeparam name="TMessage">The type of message the recipient handles.</typeparam>
    /// <param name="messenger">The messenger.</param>
    /// <param name="recipient">The recipient.</param>
    /// <param name="token">A token identifying the channel; only senders using the same token are routed to this recipient.</param>
    /// <param name="keepTargetAlive">If <see langword="true"/>, prevents the recipient from being garbage-collected for the duration of the registration.</param>
    public static void Register<TMessage>(
        this IMessenger messenger,
        IRecipient<TMessage> recipient,
        object? token,
        bool keepTargetAlive = false)
    {
        ArgumentNullException.ThrowIfNull(messenger);
        ArgumentNullException.ThrowIfNull(recipient);

        messenger.Register<TMessage>(recipient, token, recipient.Receive, keepTargetAlive);
    }

    /// <summary>
    /// Registers a recipient for messages of type <typeparamref name="TMessage"/> and of the types derived
    /// from it (or implementing it, when it is an interface).
    /// </summary>
    /// <typeparam name="TMessage">The type of message the recipient handles.</typeparam>
    /// <param name="messenger">The messenger.</param>
    /// <param name="recipient">The recipient.</param>
    /// <param name="keepTargetAlive">If <see langword="true"/>, prevents the recipient from being garbage-collected for the duration of the registration.</param>
    public static void RegisterDerived<TMessage>(
        this IMessenger messenger,
        IRecipient<TMessage> recipient,
        bool keepTargetAlive = false)
    {
        ArgumentNullException.ThrowIfNull(messenger);
        ArgumentNullException.ThrowIfNull(recipient);

        messenger.Register<TMessage>(recipient, receiveDerivedMessagesToo: true, recipient.Receive, keepTargetAlive);
    }

    /// <summary>
    /// Registers a recipient for messages of type <typeparamref name="TMessage"/> and of the types derived
    /// from it (or implementing it, when it is an interface), sent with <paramref name="token"/>.
    /// </summary>
    /// <typeparam name="TMessage">The type of message the recipient handles.</typeparam>
    /// <param name="messenger">The messenger.</param>
    /// <param name="recipient">The recipient.</param>
    /// <param name="token">The token messages must be sent with to reach the recipient.</param>
    /// <param name="keepTargetAlive">If <see langword="true"/>, prevents the recipient from being garbage-collected for the duration of the registration.</param>
    public static void RegisterDerived<TMessage>(
        this IMessenger messenger,
        IRecipient<TMessage> recipient,
        object? token,
        bool keepTargetAlive = false)
    {
        ArgumentNullException.ThrowIfNull(messenger);
        ArgumentNullException.ThrowIfNull(recipient);

        messenger.Register<TMessage>(recipient, token, receiveDerivedMessagesToo: true, recipient.Receive, keepTargetAlive);
    }

    /// <summary>
    /// Unregisters a recipient registered through one of the <see cref="IRecipient{TMessage}"/>-based
    /// <c>Register</c> or <c>RegisterDerived</c> overloads.
    /// </summary>
    /// <typeparam name="TMessage">The type of message the recipient was registered for.</typeparam>
    /// <param name="messenger">The messenger.</param>
    /// <param name="recipient">The recipient.</param>
    public static void UnRegister<TMessage>(
        this IMessenger messenger,
        IRecipient<TMessage> recipient)
    {
        ArgumentNullException.ThrowIfNull(messenger);
        ArgumentNullException.ThrowIfNull(recipient);

        messenger.UnRegister<TMessage>(recipient, recipient.Receive);
    }

    /// <summary>
    /// Sends a request message and returns it, once a recipient replied, so the sender reads the answer from it:
    /// <c>User user = messenger.Request(new CurrentUserRequest());</c>, or
    /// <c>var customers = await messenger.Request(new CustomersRequest());</c> for an
    /// <see cref="AsyncRequestMessage{TResponse}"/>.
    /// </summary>
    /// <typeparam name="TMessage">
    /// The type of the message, which recipients registered for: the message is delivered as this type.
    /// </typeparam>
    /// <param name="messenger">The messenger.</param>
    /// <param name="message">The message.</param>
    /// <returns>The message, with the answer.</returns>
    /// <exception cref="InvalidOperationException">
    /// No recipient replied, or more than one did. For a question that may go unanswered, send it with
    /// <see cref="IMessenger.Send{TMessage}(TMessage)"/> and check <see cref="IRequestMessage.HasReceivedResponse"/>.
    /// </exception>
    public static TMessage Request<TMessage>(
        this IMessenger messenger,
        TMessage message)
        where TMessage : class, IRequestMessage
    {
        ArgumentNullException.ThrowIfNull(messenger);
        ArgumentNullException.ThrowIfNull(message);

        messenger.Send(message);

        return EnsureReplied(message);
    }

    /// <summary>
    /// Sends a request message with a token and returns it, once a recipient that registered with the token replied,
    /// so the sender reads the answer from it.
    /// </summary>
    /// <typeparam name="TMessage">
    /// The type of the message, which recipients registered for: the message is delivered as this type.
    /// </typeparam>
    /// <param name="messenger">The messenger.</param>
    /// <param name="message">The message.</param>
    /// <param name="token">The token the recipients registered with.</param>
    /// <returns>The message, with the answer.</returns>
    /// <exception cref="InvalidOperationException">
    /// No recipient replied, or more than one did. For a question that may go unanswered, send it with
    /// <see cref="IMessenger.Send{TMessage}(TMessage, object)"/> and check
    /// <see cref="IRequestMessage.HasReceivedResponse"/>.
    /// </exception>
    public static TMessage Request<TMessage>(
        this IMessenger messenger,
        TMessage message,
        object token)
        where TMessage : class, IRequestMessage
    {
        ArgumentNullException.ThrowIfNull(messenger);
        ArgumentNullException.ThrowIfNull(message);

        messenger.Send(message, token);

        return EnsureReplied(message);
    }

    private static TMessage EnsureReplied<TMessage>(TMessage message)
        where TMessage : class, IRequestMessage
        => message.HasReceivedResponse
            ? message
            : throw RequestMessageExceptions.CreateNoResponse(message.GetType());
}