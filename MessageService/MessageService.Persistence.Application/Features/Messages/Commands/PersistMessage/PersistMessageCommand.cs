using MediatR;
using MessageService.Persistence.Application.Common;

namespace MessageService.Persistence.Application.Features.Messages.Commands.PersistMessage;

/// <summary>
/// Command to persist a message received from the message queue.
/// </summary>
public sealed record PersistMessageCommand : IRequest<Result>
{
    /// <summary>
    /// Unique identifier for this message instance.
    /// </summary>
    public required Guid MessageId { get; init; }

    /// <summary>
    /// Identifier of the conversation this message belongs to.
    /// </summary>
    public required Guid ConversationId { get; init; }

    /// <summary>
    /// Identifier of the user who sent this message.
    /// </summary>
    public required Guid SenderId { get; init; }

    /// <summary>
    /// The actual message content/body.
    /// </summary>
    public required string Content { get; init; }

    /// <summary>
    /// Client-provided message identifier for idempotency.
    /// </summary>
    public string? ClientMessageId { get; init; }

    /// <summary>
    /// Timestamp when the message was sent by the client.
    /// </summary>
    public DateTimeOffset? SentAt { get; init; }

    /// <summary>
    /// Correlation identifier for distributed tracing.
    /// </summary>
    public string? CorrelationId { get; init; }

    /// <summary>
    /// Optional metadata as key-value pairs.
    /// </summary>
    public IReadOnlyDictionary<string, string>? Metadata { get; init; }
}
