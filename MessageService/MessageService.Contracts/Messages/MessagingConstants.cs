namespace MessageService.Contracts.Messages;

/// <summary>
/// Constants for RabbitMQ queue and exchange configuration.
/// </summary>
public static class MessagingConstants
{
    /// <summary>
    /// Exchange name for message publishing.
    /// </summary>
    public const string MessageExchange = "messages.exchange";

    /// <summary>
    /// Queue name for message persistence.
    /// </summary>
    public const string MessagePersistenceQueue = "messages.persistence.queue";

    /// <summary>
    /// Routing key for message persistence.
    /// </summary>
    public const string MessagePersistenceRoutingKey = "message.persist";

    /// <summary>
    /// Dead letter exchange for failed messages.
    /// </summary>
    public const string DeadLetterExchange = "messages.dlx";

    /// <summary>
    /// Dead letter queue for failed messages.
    /// </summary>
    public const string DeadLetterQueue = "messages.dlq";
}
