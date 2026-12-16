namespace Atc.XamlToolkit.Messaging;

/// <summary>
/// A message that asks a question over the messenger whose answer may take time. A recipient answers it with
/// <see cref="Reply(TResponse)"/>, or with a task, such as a load from a database; the sender awaits the message or
/// <see cref="Response"/>. Derive a message type of your own from it, which recipients register for.
/// </summary>
/// <typeparam name="TResponse">The type of the answer.</typeparam>
/// <remarks>
/// <para>
/// Send it with <see cref="MessengerExtensions.Request{TMessage}(IMessenger, TMessage)"/>, which throws when no
/// recipient replied, before anything is awaited. For a question that may go unanswered, send it with
/// <see cref="IMessenger.Send{TMessage}(TMessage)"/> and check <see cref="HasReceivedResponse"/>.
/// </para>
/// <para>
/// One recipient replies: a second reply throws, and the exception stops the delivery to the remaining recipients
/// and reaches the sender.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// public sealed class CustomersRequest : AsyncRequestMessage&lt;IReadOnlyList&lt;Customer&gt;&gt;;
///
/// // A recipient, typically a service, answers it with a task.
/// messenger.Register&lt;CustomersRequest&gt;(this, m =&gt; m.Reply(repository.GetAllAsync()));
///
/// // The sender awaits the answer.
/// IReadOnlyList&lt;Customer&gt; customers = await messenger.Request(new CustomersRequest());
/// </code>
/// </example>
public class AsyncRequestMessage<TResponse> : IRequestMessage
{
    private Task<TResponse>? response;

    /// <summary>
    /// Gets the task that gives the answer a recipient replied with.
    /// </summary>
    /// <exception cref="InvalidOperationException">No recipient replied.</exception>
    public Task<TResponse> Response
        => HasReceivedResponse
            ? response!
            : throw RequestMessageExceptions.CreateNoResponse(GetType());

    /// <inheritdoc />
    public bool HasReceivedResponse { get; private set; }

    /// <summary>
    /// Answers the message with a value.
    /// </summary>
    /// <param name="response">The answer.</param>
    /// <exception cref="InvalidOperationException">A recipient already replied.</exception>
    public void Reply(TResponse response)
        => Reply(Task.FromResult(response));

    /// <summary>
    /// Answers the message with a task that gives the answer.
    /// </summary>
    /// <param name="response">The task that gives the answer.</param>
    /// <exception cref="InvalidOperationException">A recipient already replied.</exception>
    public void Reply(Task<TResponse> response)
    {
        ArgumentNullException.ThrowIfNull(response);

        if (HasReceivedResponse)
        {
            throw RequestMessageExceptions.CreateDuplicateReply(GetType());
        }

        this.response = response;
        HasReceivedResponse = true;
    }

    /// <summary>
    /// Gets the awaiter of <see cref="Response"/>, so the message itself can be awaited.
    /// </summary>
    /// <returns>The awaiter of <see cref="Response"/>.</returns>
    /// <exception cref="InvalidOperationException">No recipient replied.</exception>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public TaskAwaiter<TResponse> GetAwaiter()
        => Response.GetAwaiter();
}