namespace MessageService.Contracts.Messages;

/// <summary>
/// Message envelope used for RabbitMQ communication between IngressService and PersistenceService.
/// This is the canonical format for message transfer across service boundaries.
/// </summary>
public sealed record MessageEnvelope
{
    /// <summary>
    /// Unique identifier for this message instance (server-generated or client-provided).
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
    /// Client-provided message identifier for idempotency and deduplication.
    /// </summary>
    public string? ClientMessageId { get; init; }

    /// <summary>
    /// Timestamp when the message was sent by the client (optional).
    /// </summary>
    public DateTimeOffset? SentAt { get; init; }

    /// <summary>
    /// Correlation identifier for distributed tracing.
    /// </summary>
    public string? CorrelationId { get; init; }

    /// <summary>
    /// Trace identifier for distributed tracing integration (e.g., OpenTelemetry).
    /// </summary>
    public string? TraceId { get; init; }

    /// <summary>
    /// Optional metadata as key-value pairs for extensibility.
    /// </summary>
    public IReadOnlyDictionary<string, string>? Metadata { get; init; }
}
