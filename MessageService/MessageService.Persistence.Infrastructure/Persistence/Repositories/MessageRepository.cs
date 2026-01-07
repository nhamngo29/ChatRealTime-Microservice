using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MessageService.Persistence.Application.Interfaces;
using MessageService.Persistence.Domain.Entities;
using MessageService.Persistence.Infrastructure.Configuration;
using MessageService.Persistence.Infrastructure.Persistence.Documents;

namespace MessageService.Persistence.Infrastructure.Persistence.Repositories;

/// <summary>
/// MongoDB implementation of IMessageRepository.
/// </summary>
public sealed class MessageRepository : IMessageRepository
{
    private readonly IMongoCollection<MessageDocument> _collection;
    private readonly ILogger<MessageRepository> _logger;

    public MessageRepository(
        IMongoClient mongoClient,
        IOptions<MongoDbSettings> settings,
        ILogger<MessageRepository> logger)
    {
        var database = mongoClient.GetDatabase(settings.Value.DatabaseName);
        _collection = database.GetCollection<MessageDocument>(settings.Value.MessagesCollectionName);
        _logger = logger;
    }

    public async Task SaveAsync(Message message, CancellationToken cancellationToken = default)
    {
        var document = MessageDocument.FromEntity(message);

        try
        {
            await _collection.InsertOneAsync(document, cancellationToken: cancellationToken);
            
            _logger.LogDebug(
                "Message saved to MongoDB. Id: {MessageId}, ConversationId: {ConversationId}",
                message.Id,
                message.ConversationId);
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            _logger.LogWarning(
                "Duplicate message detected during save. Id: {MessageId}",
                message.Id);
            // Idempotent behavior - don't throw for duplicates
        }
    }

    public async Task<Message?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var filter = Builders<MessageDocument>.Filter.Eq(x => x.Id, id.ToString());
        var document = await _collection.Find(filter).FirstOrDefaultAsync(cancellationToken);

        return document?.ToEntity();
    }

    public async Task<bool> ExistsByClientMessageIdAsync(
        string clientMessageId,
        Guid conversationId,
        CancellationToken cancellationToken = default)
    {
        var filter = Builders<MessageDocument>.Filter.And(
            Builders<MessageDocument>.Filter.Eq(x => x.ClientMessageId, clientMessageId),
            Builders<MessageDocument>.Filter.Eq(x => x.ConversationId, conversationId.ToString()));

        var count = await _collection.CountDocumentsAsync(
            filter,
            new CountOptions { Limit = 1 },
            cancellationToken);

        return count > 0;
    }

    public async Task<IReadOnlyList<Message>> GetByConversationIdAsync(
        Guid conversationId,
        int skip = 0,
        int take = 50,
        CancellationToken cancellationToken = default)
    {
        var filter = Builders<MessageDocument>.Filter.Eq(
            x => x.ConversationId, 
            conversationId.ToString());

        var documents = await _collection
            .Find(filter)
            .SortByDescending(x => x.CreatedAt)
            .Skip(skip)
            .Limit(take)
            .ToListAsync(cancellationToken);

        return documents.Select(d => d.ToEntity()).ToList();
    }
}
