namespace Atc.XamlToolkit.Messaging;

/// <summary>
/// A message that asks a question over the messenger. A recipient answers it with <see cref="Reply"/>; the sender
/// reads the answer from <see cref="Response"/>, or converts the message to <typeparamref name="TResponse"/>.
/// Derive a message type of your own from it, which recipients register for.
/// </summary>
/// <typeparam name="TResponse">The type of the answer.</typeparam>
/// <remarks>
/// <para>
/// Send it with <see cref="MessengerExtensions.Request{TMessage}(IMessenger, TMessage)"/>, which throws when no
/// recipient replied. For a question that may go unanswered, send it with <see cref="IMessenger.Send{TMessage}(TMessage)"/>
/// and check <see cref="HasReceivedResponse"/>.
/// </para>
/// <para>
/// One recipient replies: a second <see cref="Reply"/> throws, and the exception stops the delivery to the
/// remaining recipients and reaches the sender. A recipient that should only answer when no other did checks
/// <see cref="HasReceivedResponse"/> first.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// public sealed class CurrentUserRequest : RequestMessage&lt;User&gt;;
///
/// // A recipient, typically a service, answers it.
/// messenger.Register&lt;CurrentUserRequest&gt;(this, m =&gt; m.Reply(currentUser));
///
/// // The sender gets the answer.
/// User user = messenger.Request(new CurrentUserRequest());
/// </code>
/// </example>
public class RequestMessage<TResponse> : IRequestMessage
{
    private TResponse response = default!;

    /// <summary>
    /// Gets the answer a recipient gave with <see cref="Reply"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">No recipient replied.</exception>
    public TResponse Response
        => HasReceivedResponse
            ? response
            : throw RequestMessageExceptions.CreateNoResponse(GetType());

    /// <inheritdoc />
    public bool HasReceivedResponse { get; private set; }

    /// <summary>
    /// Converts the message to the answer a recipient gave, so <c>User user = messenger.Request(new CurrentUserRequest());</c>
    /// reads the answer.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <exception cref="InvalidOperationException">No recipient replied.</exception>
    [SuppressMessage("Usage", "CA2225:Operator overloads have named alternates", Justification = "Response is the named alternate.")]
    public static implicit operator TResponse(RequestMessage<TResponse> message)
    {
        ArgumentNullException.ThrowIfNull(message);

        return message.Response;
    }

    /// <summary>
    /// Answers the message.
    /// </summary>
    /// <param name="response">The answer.</param>
    /// <exception cref="InvalidOperationException">A recipient already replied.</exception>
    public void Reply(TResponse response)
    {
        if (HasReceivedResponse)
        {
            throw RequestMessageExceptions.CreateDuplicateReply(GetType());
        }

        this.response = response;
        HasReceivedResponse = true;
    }
}