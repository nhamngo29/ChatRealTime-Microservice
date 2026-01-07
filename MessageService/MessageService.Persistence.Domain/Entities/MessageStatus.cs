namespace MessageService.Persistence.Domain.Entities;

/// <summary>
/// Represents the status of a message in the persistence layer.
/// </summary>
public enum MessageStatus
{
    /// <summary>
    /// Message has been successfully stored.
    /// </summary>
    Stored = 0,

    /// <summary>
    /// Message has been delivered to recipients.
    /// </summary>
    Delivered = 1,

    /// <summary>
    /// Message processing or storage failed.
    /// </summary>
    Failed = 2
}
