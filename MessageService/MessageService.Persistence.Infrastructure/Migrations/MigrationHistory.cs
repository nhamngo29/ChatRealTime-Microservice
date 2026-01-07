using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace MessageService.Persistence.Infrastructure.Migrations;

/// <summary>
/// Document that tracks applied migrations in MongoDB.
/// Stored in the _migrations collection.
/// </summary>
public sealed class MigrationHistory
{
    /// <summary>
    /// MongoDB document identifier.
    /// </summary>
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    /// <summary>
    /// The version number of the applied migration.
    /// </summary>
    [BsonElement("version")]
    public required int Version { get; set; }

    /// <summary>
    /// The name/description of the migration.
    /// </summary>
    [BsonElement("name")]
    public required string Name { get; set; }

    /// <summary>
    /// The timestamp when the migration was applied.
    /// </summary>
    [BsonElement("appliedAt")]
    public DateTimeOffset AppliedAt { get; set; }

    /// <summary>
    /// The duration of the migration execution in milliseconds.
    /// </summary>
    [BsonElement("durationMs")]
    public long DurationMs { get; set; }

    /// <summary>
    /// Indicates whether the migration was successful.
    /// </summary>
    [BsonElement("success")]
    public bool Success { get; set; }

    /// <summary>
    /// Error message if the migration failed.
    /// </summary>
    [BsonElement("errorMessage")]
    public string? ErrorMessage { get; set; }
}
