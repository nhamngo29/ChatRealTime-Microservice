using MessageService.Persistence.Domain.Entities;

namespace MessageService.Persistence.Infrastructure.Persistence.Documents;

/// <summary>
/// MongoDB document representation of a Message entity.
/// Maps between domain entity and database storage format.
/// </summary>
internal sealed class MessageDocument
{
    /// <summary>
    /// Unique identifier stored as string for MongoDB compatibility.
    /// </summary>
    public required string Id { get; set; }

    /// <summary>
    /// Conversation identifier.
    /// </summary>
    public required string ConversationId { get; set; }

    /// <summary>
    /// Sender user identifier.
    /// </summary>
    public required string SenderId { get; set; }

    /// <summary>
    /// Message content.
    /// </summary>
    public required string Content { get; set; }

    /// <summary>
    /// Client-provided message identifier for deduplication.
    /// </summary>
    public string? ClientMessageId { get; set; }

    /// <summary>
    /// Server-side timestamp when persisted.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Client-side timestamp when sent.
    /// </summary>
    public DateTimeOffset? SentAt { get; set; }

    /// <summary>
    /// Message status.
    /// </summary>
    public string Status { get; set; } = nameof(MessageStatus.Stored);

    /// <summary>
    /// Optional metadata.
    /// </summary>
    public Dictionary<string, string>? Metadata { get; set; }

    /// <summary>
    /// Maps domain entity to document.
    /// </summary>
    public static MessageDocument FromEntity(Message message)
    {
        return new MessageDocument
        {
            Id = message.Id.ToString(),
            ConversationId = message.ConversationId.ToString(),
            SenderId = message.SenderId.ToString(),
            Content = message.Content,
            ClientMessageId = message.ClientMessageId,
            CreatedAt = message.CreatedAt,
            SentAt = message.SentAt,
            Status = message.Status.ToString(),
            Metadata = message.Metadata?.ToDictionary(x => x.Key, x => x.Value)
        };
    }

    /// <summary>
    /// Maps document to domain entity.
    /// </summary>
    public Message ToEntity()
    {
        var message = Message.Create(
            id: Guid.Parse(Id),
            conversationId: Guid.Parse(ConversationId),
            senderId: Guid.Parse(SenderId),
            content: Content,
            clientMessageId: ClientMessageId,
            sentAt: SentAt,
            metadata: Metadata);

        // Apply status via reflection or use a factory method
        // For now, the entity is created with Stored status by default
        return message;
    }
}
