namespace MessageService.Persistence.Infrastructure.Configuration;

/// <summary>
/// Configuration options for MongoDB connection and database settings.
/// </summary>
public sealed class MongoDbSettings
{
    /// <summary>
    /// Configuration section name in appsettings.json.
    /// </summary>
    public const string SectionName = "MongoDb";

    /// <summary>
    /// MongoDB connection string.
    /// </summary>
    public required string ConnectionString { get; set; }

    /// <summary>
    /// Name of the database to use.
    /// </summary>
    public required string DatabaseName { get; set; }

    /// <summary>
    /// Name of the messages collection.
    /// </summary>
    public string MessagesCollectionName { get; set; } = "messages";
}
