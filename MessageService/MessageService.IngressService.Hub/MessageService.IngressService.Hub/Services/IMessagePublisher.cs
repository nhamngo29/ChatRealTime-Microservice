using MessageService.Contracts.Messages;

namespace MessageService.IngressService.Hub.Services;

/// <summary>
/// Abstraction for publishing messages to the message queue.
/// </summary>
public interface IMessagePublisher
{
    /// <summary>
    /// Publishes a single message envelope to the queue.
    /// </summary>
    /// <param name="envelope">The message envelope to publish.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if published successfully, false otherwise.</returns>
    Task<bool> PublishAsync(MessageEnvelope envelope, CancellationToken cancellationToken = default);

    /// <summary>
    /// Publishes multiple message envelopes to the queue.
    /// </summary>
    /// <param name="envelopes">The message envelopes to publish.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Results for each envelope indicating success or failure.</returns>
    Task<IReadOnlyList<(MessageEnvelope Envelope, bool Success, string? Error)>> PublishBatchAsync(
        IEnumerable<MessageEnvelope> envelopes,
        CancellationToken cancellationToken = default);
}
