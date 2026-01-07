using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MessageService.Persistence.Infrastructure.Configuration;
using MessageService.Persistence.Infrastructure.Persistence.Documents;

namespace MessageService.Persistence.Infrastructure.Migrations.Scripts;

/// <summary>
/// Initial migration: Creates the messages collection with required indexes.
/// </summary>
public sealed class V001_CreateMessagesCollection : IMigration
{
    private readonly IMongoClient _mongoClient;
    private readonly MongoDbSettings _settings;
    private readonly ILogger<V001_CreateMessagesCollection> _logger;

    public V001_CreateMessagesCollection(
        IMongoClient mongoClient,
        IOptions<MongoDbSettings> settings,
        ILogger<V001_CreateMessagesCollection> logger)
    {
        _mongoClient = mongoClient;
        _settings = settings.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    public int Version => 1;

    /// <inheritdoc />
    public string Name => "CreateMessagesCollection";

    /// <inheritdoc />
    public async Task UpAsync(CancellationToken cancellationToken = default)
    {
        var database = _mongoClient.GetDatabase(_settings.DatabaseName);

        // Check if collection already exists
        var collections = await database
            .ListCollectionNamesAsync(cancellationToken: cancellationToken);
        var collectionList = await collections.ToListAsync(cancellationToken);

        if (!collectionList.Contains(_settings.MessagesCollectionName))
        {
            _logger.LogInformation("Creating collection '{CollectionName}'...", _settings.MessagesCollectionName);
            await database.CreateCollectionAsync(_settings.MessagesCollectionName, cancellationToken: cancellationToken);
        }

        var collection = database.GetCollection<MessageDocument>(_settings.MessagesCollectionName);

        _logger.LogInformation("Creating indexes on '{CollectionName}'...", _settings.MessagesCollectionName);

        var indexModels = new List<CreateIndexModel<MessageDocument>>
        {
            // Index on ConversationId for efficient message retrieval
            new(
                Builders<MessageDocument>.IndexKeys.Ascending(x => x.ConversationId),
                new CreateIndexOptions { Name = "idx_conversationId" }),

            // Compound index for pagination queries
            new(
                Builders<MessageDocument>.IndexKeys
                    .Ascending(x => x.ConversationId)
                    .Descending(x => x.CreatedAt),
                new CreateIndexOptions { Name = "idx_conversationId_createdAt" }),

            // Unique index for deduplication
            new(
                Builders<MessageDocument>.IndexKeys
                    .Ascending(x => x.ConversationId)
                    .Ascending(x => x.ClientMessageId),
                new CreateIndexOptions
                {
                    Name = "idx_deduplication",
                    Unique = true,
                    Sparse = true // Allow null ClientMessageId
                }),

            // Index on SenderId for user message queries
            new(
                Builders<MessageDocument>.IndexKeys.Ascending(x => x.SenderId),
                new CreateIndexOptions { Name = "idx_senderId" }),

            // Index on Status for filtering
            new(
                Builders<MessageDocument>.IndexKeys.Ascending(x => x.Status),
                new CreateIndexOptions { Name = "idx_status" }),

            // Index on CreatedAt for time-based queries
            new(
                Builders<MessageDocument>.IndexKeys.Descending(x => x.CreatedAt),
                new CreateIndexOptions { Name = "idx_createdAt" })
        };

        await collection.Indexes.CreateManyAsync(indexModels, cancellationToken);

        _logger.LogInformation("Successfully created {Count} indexes.", indexModels.Count);
    }

    /// <inheritdoc />
    public async Task DownAsync(CancellationToken cancellationToken = default)
    {
        var database = _mongoClient.GetDatabase(_settings.DatabaseName);

        _logger.LogInformation("Dropping collection '{CollectionName}'...", _settings.MessagesCollectionName);
        await database.DropCollectionAsync(_settings.MessagesCollectionName, cancellationToken);

        _logger.LogInformation("Successfully dropped collection '{CollectionName}'.", _settings.MessagesCollectionName);
    }
}
