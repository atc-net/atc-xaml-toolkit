namespace Atc.XamlToolkit.Messaging;

/// <summary>
/// A message that asks a question over the messenger, for a recipient to answer:
/// <see cref="RequestMessage{TResponse}"/> or <see cref="AsyncRequestMessage{TResponse}"/>.
/// </summary>
public interface IRequestMessage
{
    /// <summary>
    /// Gets a value indicating whether a recipient replied to the message.
    /// </summary>
    bool HasReceivedResponse { get; }
}