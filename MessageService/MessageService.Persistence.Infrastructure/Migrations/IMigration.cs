namespace MessageService.Persistence.Infrastructure.Migrations;

/// <summary>
/// Interface for MongoDB migrations.
/// Each migration represents a versioned database schema change.
/// </summary>
public interface IMigration
{
    /// <summary>
    /// Gets the version number of the migration.
    /// Migrations are executed in ascending order by version.
    /// </summary>
    int Version { get; }

    /// <summary>
    /// Gets the name/description of the migration.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Applies the migration to the database.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task UpAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Rolls back the migration from the database.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task DownAsync(CancellationToken cancellationToken = default);
}
