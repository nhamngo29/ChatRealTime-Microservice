using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Driver;
using MessageService.Persistence.Application.Interfaces;
using MessageService.Persistence.Infrastructure.Configuration;
using MessageService.Persistence.Infrastructure.Migrations;
using MessageService.Persistence.Infrastructure.Migrations.Scripts;
using MessageService.Persistence.Infrastructure.Persistence;
using MessageService.Persistence.Infrastructure.Persistence.Repositories;

namespace MessageService.Persistence.Infrastructure;

/// <summary>
/// Extension methods for registering Infrastructure layer services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds Infrastructure layer services to the service collection.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Configure MongoDB settings
        services.Configure<MongoDbSettings>(
            configuration.GetSection(MongoDbSettings.SectionName));

        // Register MongoDB client as singleton
        services.AddSingleton<IMongoClient>(sp =>
        {
            var settings = configuration
                .GetSection(MongoDbSettings.SectionName)
                .Get<MongoDbSettings>()
                ?? throw new InvalidOperationException("MongoDB settings not configured.");

            return new MongoClient(settings.ConnectionString);
        });

        // Register MongoDB initializer
        services.AddSingleton<MongoDbInitializer>();

        // Register migration services
        services.AddMigrations();

        // Register repositories
        services.AddScoped<IMessageRepository, MessageRepository>();

        return services;
    }

    /// <summary>
    /// Registers MongoDB migration services and scripts.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    private static IServiceCollection AddMigrations(this IServiceCollection services)
    {
        // Register migration runner
        services.AddSingleton<MigrationRunner>();

        // Register all migration scripts
        // Add new migrations here in order:
        services.AddSingleton<IMigration, V001_CreateMessagesCollection>();

        return services;
    }

    /// <summary>
    /// Initializes the infrastructure (creates indexes, etc.).
    /// Should be called during application startup.
    /// </summary>
    public static async Task InitializeInfrastructureAsync(
        this IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        var initializer = serviceProvider.GetRequiredService<MongoDbInitializer>();
        await initializer.InitializeAsync(cancellationToken);
    }

    /// <summary>
    /// Runs all pending MongoDB migrations.
    /// Should be called during application startup after InitializeInfrastructureAsync.
    /// </summary>
    /// <param name="serviceProvider">The service provider.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of migrations applied.</returns>
    public static async Task<int> MigrateAsync(
        this IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        var migrationRunner = serviceProvider.GetRequiredService<MigrationRunner>();
        return await migrationRunner.MigrateAsync(cancellationToken);
    }

    /// <summary>
    /// Rolls back the last applied migration.
    /// </summary>
    /// <param name="serviceProvider">The service provider.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>True if a migration was rolled back.</returns>
    public static async Task<bool> RollbackMigrationAsync(
        this IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        var migrationRunner = serviceProvider.GetRequiredService<MigrationRunner>();
        return await migrationRunner.RollbackAsync(cancellationToken);
    }
}
