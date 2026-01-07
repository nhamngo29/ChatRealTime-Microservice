using MessageService.Persistence.Domain.Entities;

namespace MessageService.Persistence.Application.Interfaces;

/// <summary>
/// Repository interface for Message entity persistence operations.
/// </summary>
public interface IMessageRepository
{
    /// <summary>
    /// Saves a message to the data store.
    /// </summary>
    /// <param name="message">The message entity to save.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task SaveAsync(Message message, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a message by its unique identifier.
    /// </summary>
    /// <param name="id">The message identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The message if found, null otherwise.</returns>
    Task<Message?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if a message with the given client message ID already exists for deduplication.
    /// </summary>
    /// <param name="clientMessageId">The client-provided message identifier.</param>
    /// <param name="conversationId">The conversation identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if a duplicate exists, false otherwise.</returns>
    Task<bool> ExistsByClientMessageIdAsync(
        string clientMessageId, 
        Guid conversationId, 
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves messages for a specific conversation with pagination.
    /// </summary>
    /// <param name="conversationId">The conversation identifier.</param>
    /// <param name="skip">Number of messages to skip.</param>
    /// <param name="take">Number of messages to take.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Collection of messages.</returns>
    Task<IReadOnlyList<Message>> GetByConversationIdAsync(
        Guid conversationId, 
        int skip = 0, 
        int take = 50, 
        CancellationToken cancellationToken = default);
}
