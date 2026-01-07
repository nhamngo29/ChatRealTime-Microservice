namespace MessageService.IngressService.Hub.Configuration;

/// <summary>
/// Configuration options for RabbitMQ connection and publisher settings.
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
    /// Name of the exchange to publish to.
    /// </summary>
    public string ExchangeName { get; set; } = "messages.exchange";

    /// <summary>
    /// Routing key for message persistence.
    /// </summary>
    public string RoutingKey { get; set; } = "message.persist";

    /// <summary>
    /// Enable publisher confirms for reliability.
    /// </summary>
    public bool EnablePublisherConfirms { get; set; } = true;

    /// <summary>
    /// Timeout for publisher confirms in milliseconds.
    /// </summary>
    public int PublisherConfirmTimeoutMs { get; set; } = 5000;
}
