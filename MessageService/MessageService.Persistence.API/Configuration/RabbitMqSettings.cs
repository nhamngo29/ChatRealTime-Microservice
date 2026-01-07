namespace MessageService.Persistence.API.Configuration;

/// <summary>
/// Configuration options for RabbitMQ connection and consumer settings.
/// </summary>
public sealed class RabbitMqSettings
{
    /// <summary>
    /// Configuration section name in appsettings.json.
    /// </summary>
    public const string SectionName = "RabbitMq";

    /// <summary>
    /// RabbitMQ host name.
    /// </summary>
    public string HostName { get; set; } = "localhost";

    /// <summary>
    /// RabbitMQ port.
    /// </summary>
    public int Port { get; set; } = 5672;

    /// <summary>
    /// RabbitMQ username.
    /// </summary>
    public string UserName { get; set; } = "guest";

    /// <summary>
    /// RabbitMQ password.
    /// </summary>
    public string Password { get; set; } = "guest";

    /// <summary>
    /// RabbitMQ virtual host.
    /// </summary>
    public string VirtualHost { get; set; } = "/";

    /// <summary>
    /// Name of the exchange to consume from.
    /// </summary>
    public string ExchangeName { get; set; } = "messages.exchange";

    /// <summary>
    /// Name of the queue to consume from.
    /// </summary>
    public string QueueName { get; set; } = "messages.persistence.queue";

    /// <summary>
    /// Routing key for binding.
    /// </summary>
    public string RoutingKey { get; set; } = "message.persist";

    /// <summary>
    /// Dead letter exchange name.
    /// </summary>
    public string DeadLetterExchange { get; set; } = "messages.dlx";

    /// <summary>
    /// Dead letter queue name.
    /// </summary>
    public string DeadLetterQueue { get; set; } = "messages.dlq";

    /// <summary>
    /// Number of prefetched messages per consumer.
    /// </summary>
    public ushort PrefetchCount { get; set; } = 10;

    /// <summary>
    /// Maximum retry count before sending to dead letter queue.
    /// </summary>
    public int MaxRetryCount { get; set; } = 3;
}
