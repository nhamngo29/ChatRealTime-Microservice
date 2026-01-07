using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MessageService.Persistence.Infrastructure.Configuration;
using MessageService.Persistence.Infrastructure.Migrations;

namespace MessageService.Persistence.Infrastructure.Persistence;

/// <summary>
/// Initializes MongoDB database and runs migrations.
/// </summary>
public sealed class MongoDbInitializer
{
    private readonly IMongoClient _mongoClient;
    private readonly MongoDbSettings _settings;
    private readonly MigrationRunner _migrationRunner;
    private readonly ILogger<MongoDbInitializer> _logger;

    public MongoDbInitializer(
        IMongoClient mongoClient,
        IOptions<MongoDbSettings> settings,
        MigrationRunner migrationRunner,
        ILogger<MongoDbInitializer> logger)
    {
        _mongoClient = mongoClient;
        _settings = settings.Value;
        _migrationRunner = migrationRunner;
        _logger = logger;
    }

    /// <summary>
    /// Initializes the MongoDB database by running all pending migrations.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Initializing MongoDB database '{DatabaseName}'...", _settings.DatabaseName);

        try
        {
            // Verify connection
            await VerifyConnectionAsync(cancellationToken);

            // Run migrations
            var migrationsApplied = await _migrationRunner.MigrateAsync(cancellationToken);

            var currentVersion = await _migrationRunner.GetCurrentVersionAsync(cancellationToken);
            _logger.LogInformation(
                "MongoDB initialization complete. Applied {Count} migration(s). Current version: {Version}",
                migrationsApplied,
                currentVersion);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize MongoDB database.");
            throw;
        }
    }

    /// <summary>
    /// Verifies the MongoDB connection is working.
    /// </summary>
    private async Task VerifyConnectionAsync(CancellationToken cancellationToken)
    {
        _logger.LogDebug("Verifying MongoDB connection...");

        var database = _mongoClient.GetDatabase(_settings.DatabaseName);
        
        // Ping the database to verify connection
        await database.RunCommandAsync<MongoDB.Bson.BsonDocument>(
            new MongoDB.Bson.BsonDocument("ping", 1),
            cancellationToken: cancellationToken);

        _logger.LogDebug("MongoDB connection verified successfully.");
    }
}
