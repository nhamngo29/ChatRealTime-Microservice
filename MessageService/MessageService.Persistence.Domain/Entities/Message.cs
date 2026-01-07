namespace MessageService.Persistence.Domain.Entities;

/// <summary>
/// Represents a chat message stored in the persistence layer.
/// This is the core domain entity following Clean Architecture principles.
/// </summary>
public sealed class Message
{
    /// <summary>
    /// Unique identifier for this message.
    /// </summary>
    public Guid Id { get; private set; }

    /// <summary>
    /// Identifier of the conversation this message belongs to.
    /// </summary>
    public Guid ConversationId { get; private set; }

    /// <summary>
    /// Identifier of the user who sent this message.
    /// </summary>
    public Guid SenderId { get; private set; }

    /// <summary>
    /// The actual message content/body.
    /// </summary>
    public string Content { get; private set; }

    /// <summary>
    /// Client-provided message identifier for idempotency and deduplication.
    /// </summary>
    public string? ClientMessageId { get; private set; }

    /// <summary>
    /// Server-side timestamp when the message was persisted.
    /// </summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Optional timestamp when the message was sent by the client.
    /// </summary>
    public DateTimeOffset? SentAt { get; private set; }

    /// <summary>
    /// Current status of the message.
    /// </summary>
    public MessageStatus Status { get; private set; }

    /// <summary>
    /// Optional metadata as key-value pairs.
    /// </summary>
    public IReadOnlyDictionary<string, string>? Metadata { get; private set; }

    /// <summary>
    /// Private constructor for ORM/serialization.
    /// </summary>
    private Message()
    {
        Content = string.Empty;
    }

    /// <summary>
    /// Creates a new message instance.
    /// </summary>
    public static Message Create(
        Guid id,
        Guid conversationId,
        Guid senderId,
        string content,
        string? clientMessageId = null,
        DateTimeOffset? sentAt = null,
        IReadOnlyDictionary<string, string>? metadata = null)
    {
        if (id == Guid.Empty)
            throw new MessageDomainException("Message ID cannot be empty.");

        if (conversationId == Guid.Empty)
            throw new MessageDomainException("Conversation ID cannot be empty.");

        if (senderId == Guid.Empty)
            throw new MessageDomainException("Sender ID cannot be empty.");

        if (string.IsNullOrWhiteSpace(content))
            throw new MessageDomainException("Message content cannot be empty.");

        return new Message
        {
            Id = id,
            ConversationId = conversationId,
            SenderId = senderId,
            Content = content,
            ClientMessageId = clientMessageId,
            SentAt = sentAt,
            CreatedAt = DateTimeOffset.UtcNow,
            Status = MessageStatus.Stored,
            Metadata = metadata
        };
    }

    /// <summary>
    /// Marks the message as failed.
    /// </summary>
    public void MarkAsFailed()
    {
        Status = MessageStatus.Failed;
    }

    /// <summary>
    /// Marks the message as delivered.
    /// </summary>
    public void MarkAsDelivered()
    {
        if (Status != MessageStatus.Stored)
            throw new MessageDomainException("Only stored messages can be marked as delivered.");

        Status = MessageStatus.Delivered;
    }
}
