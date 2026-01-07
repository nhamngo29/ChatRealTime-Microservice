using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MessageService.Persistence.Infrastructure.Configuration;

namespace MessageService.Persistence.Infrastructure.Migrations;

/// <summary>
/// Runs MongoDB migrations in version order.
/// Tracks applied migrations in the _migrations collection.
/// </summary>
public sealed class MigrationRunner
{
    private const string MigrationsCollectionName = "_migrations";

    private readonly IMongoClient _mongoClient;
    private readonly MongoDbSettings _settings;
    private readonly IEnumerable<IMigration> _migrations;
    private readonly ILogger<MigrationRunner> _logger;

    public MigrationRunner(
        IMongoClient mongoClient,
        IOptions<MongoDbSettings> settings,
        IEnumerable<IMigration> migrations,
        ILogger<MigrationRunner> logger)
    {
        _mongoClient = mongoClient;
        _settings = settings.Value;
        _migrations = migrations;
        _logger = logger;
    }

    /// <summary>
    /// Gets the MongoDB database instance.
    /// </summary>
    private IMongoDatabase Database => _mongoClient.GetDatabase(_settings.DatabaseName);

    /// <summary>
    /// Gets the migrations collection.
    /// </summary>
    private IMongoCollection<MigrationHistory> MigrationsCollection =>
        Database.GetCollection<MigrationHistory>(MigrationsCollectionName);

    /// <summary>
    /// Runs all pending migrations in version order.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of migrations applied.</returns>
    public async Task<int> MigrateAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting MongoDB migration process...");

        var appliedVersions = await GetAppliedVersionsAsync(cancellationToken);
        var pendingMigrations = _migrations
            .Where(m => !appliedVersions.Contains(m.Version))
            .OrderBy(m => m.Version)
            .ToList();

        if (pendingMigrations.Count == 0)
        {
            _logger.LogInformation("No pending migrations found. Database is up to date.");
            return 0;
        }

        _logger.LogInformation("Found {Count} pending migration(s) to apply.", pendingMigrations.Count);

        var appliedCount = 0;
        foreach (var migration in pendingMigrations)
        {
            await ApplyMigrationAsync(migration, cancellationToken);
            appliedCount++;
        }

        _logger.LogInformation("Successfully applied {Count} migration(s).", appliedCount);
        return appliedCount;
    }

    /// <summary>
    /// Rolls back the last applied migration.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if a migration was rolled back, false if no migrations to rollback.</returns>
    public async Task<bool> RollbackAsync(CancellationToken cancellationToken = default)
    {
        var lastApplied = await MigrationsCollection
            .Find(m => m.Success)
            .SortByDescending(m => m.Version)
            .FirstOrDefaultAsync(cancellationToken);

        if (lastApplied is null)
        {
            _logger.LogWarning("No migrations to rollback.");
            return false;
        }

        var migration = _migrations.FirstOrDefault(m => m.Version == lastApplied.Version);
        if (migration is null)
        {
            _logger.LogError("Migration V{Version} not found in registered migrations.", lastApplied.Version);
            return false;
        }

        _logger.LogInformation("Rolling back migration V{Version}: {Name}...", migration.Version, migration.Name);

        var stopwatch = Stopwatch.StartNew();
        try
        {
            await migration.DownAsync(cancellationToken);
            stopwatch.Stop();

            // Remove the migration record
            await MigrationsCollection.DeleteOneAsync(
                m => m.Version == migration.Version,
                cancellationToken);

            _logger.LogInformation(
                "Successfully rolled back migration V{Version}: {Name} in {Duration}ms",
                migration.Version,
                migration.Name,
                stopwatch.ElapsedMilliseconds);

            return true;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex,
                "Failed to rollback migration V{Version}: {Name} after {Duration}ms",
                migration.Version,
                migration.Name,
                stopwatch.ElapsedMilliseconds);
            throw;
        }
    }

    /// <summary>
    /// Gets the current database version (highest applied migration version).
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The current version, or 0 if no migrations applied.</returns>
    public async Task<int> GetCurrentVersionAsync(CancellationToken cancellationToken = default)
    {
        var lastApplied = await MigrationsCollection
            .Find(m => m.Success)
            .SortByDescending(m => m.Version)
            .FirstOrDefaultAsync(cancellationToken);

        return lastApplied?.Version ?? 0;
    }

    /// <summary>
    /// Gets all applied migration history records.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of migration history records.</returns>
    public async Task<IReadOnlyList<MigrationHistory>> GetMigrationHistoryAsync(
        CancellationToken cancellationToken = default)
    {
        return await MigrationsCollection
            .Find(_ => true)
            .SortBy(m => m.Version)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Gets all registered migrations with their status.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of migrations with applied status.</returns>
    public async Task<IReadOnlyList<MigrationStatus>> GetMigrationStatusAsync(
        CancellationToken cancellationToken = default)
    {
        var appliedVersions = await GetAppliedVersionsAsync(cancellationToken);

        return _migrations
            .OrderBy(m => m.Version)
            .Select(m => new MigrationStatus(
                m.Version,
                m.Name,
                appliedVersions.Contains(m.Version)))
            .ToList();
    }

    private async Task<HashSet<int>> GetAppliedVersionsAsync(CancellationToken cancellationToken)
    {
        var applied = await MigrationsCollection
            .Find(m => m.Success)
            .Project(m => m.Version)
            .ToListAsync(cancellationToken);

        return applied.ToHashSet();
    }

    private async Task ApplyMigrationAsync(IMigration migration, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Applying migration V{Version}: {Name}...", migration.Version, migration.Name);

        var stopwatch = Stopwatch.StartNew();
        var history = new MigrationHistory
        {
            Version = migration.Version,
            Name = migration.Name,
            AppliedAt = DateTimeOffset.UtcNow,
            Success = false
        };

        try
        {
            await migration.UpAsync(cancellationToken);
            stopwatch.Stop();

            history.DurationMs = stopwatch.ElapsedMilliseconds;
            history.Success = true;

            await MigrationsCollection.InsertOneAsync(history, cancellationToken: cancellationToken);

            _logger.LogInformation(
                "Successfully applied migration V{Version}: {Name} in {Duration}ms",
                migration.Version,
                migration.Name,
                stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            history.DurationMs = stopwatch.ElapsedMilliseconds;
            history.Success = false;
            history.ErrorMessage = ex.Message;

            await MigrationsCollection.InsertOneAsync(history, cancellationToken: cancellationToken);

            _logger.LogError(ex,
                "Failed to apply migration V{Version}: {Name} after {Duration}ms",
                migration.Version,
                migration.Name,
                stopwatch.ElapsedMilliseconds);
            throw;
        }
    }
}

/// <summary>
/// Represents the status of a migration.
/// </summary>
/// <param name="Version">The migration version.</param>
/// <param name="Name">The migration name.</param>
/// <param name="IsApplied">Whether the migration has been applied.</param>
public sealed record MigrationStatus(int Version, string Name, bool IsApplied);
