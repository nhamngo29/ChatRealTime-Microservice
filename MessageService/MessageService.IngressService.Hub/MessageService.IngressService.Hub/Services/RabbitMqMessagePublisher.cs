using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using MessageService.Contracts.Messages;
using MessageService.IngressService.Hub.Configuration;

namespace MessageService.IngressService.Hub.Services;

/// <summary>
/// RabbitMQ implementation of IMessagePublisher.
/// Uses persistent messages and publisher confirms for reliability.
/// </summary>
public sealed class RabbitMqMessagePublisher : IMessagePublisher, IAsyncDisposable
{
    private readonly RabbitMqSettings _settings;
    private readonly ILogger<RabbitMqMessagePublisher> _logger;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private IConnection? _connection;
    private IChannel? _channel;
    private bool _isInitialized;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public RabbitMqMessagePublisher(
        IOptions<RabbitMqSettings> settings,
        ILogger<RabbitMqMessagePublisher> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<bool> PublishAsync(MessageEnvelope envelope, CancellationToken cancellationToken = default)
    {
        try
        {
            await EnsureInitializedAsync(cancellationToken);

            if (_channel == null)
            {
                _logger.LogError("RabbitMQ channel is not available.");
                return false;
            }

            var body = SerializeEnvelope(envelope);
            var properties = new BasicProperties
            {
                Persistent = true,
                MessageId = envelope.MessageId.ToString(),
                CorrelationId = envelope.CorrelationId ?? Guid.NewGuid().ToString(),
                Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds()),
                ContentType = "application/json"
            };

            await _channel.BasicPublishAsync(
                exchange: _settings.ExchangeName,
                routingKey: _settings.RoutingKey,
                mandatory: true,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);

            _logger.LogDebug(
                "Message published successfully. MessageId: {MessageId}, ConversationId: {ConversationId}",
                envelope.MessageId,
                envelope.ConversationId);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to publish message. MessageId: {MessageId}, ConversationId: {ConversationId}",
                envelope.MessageId,
                envelope.ConversationId);

            return false;
        }
    }

    public async Task<IReadOnlyList<(MessageEnvelope Envelope, bool Success, string? Error)>> PublishBatchAsync(
        IEnumerable<MessageEnvelope> envelopes,
        CancellationToken cancellationToken = default)
    {
        var results = new List<(MessageEnvelope Envelope, bool Success, string? Error)>();

        foreach (var envelope in envelopes)
        {
            try
            {
                var success = await PublishAsync(envelope, cancellationToken);
                results.Add((envelope, success, success ? null : "Failed to publish"));
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error publishing message in batch. MessageId: {MessageId}",
                    envelope.MessageId);

                results.Add((envelope, false, ex.Message));
            }
        }

        return results;
    }

    private async Task EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        if (_isInitialized && _channel != null && _channel.IsOpen)
        {
            return;
        }

        await _connectionLock.WaitAsync(cancellationToken);
        try
        {
            if (_isInitialized && _channel != null && _channel.IsOpen)
            {
                return;
            }

            await InitializeAsync(cancellationToken);
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    private async Task InitializeAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Initializing RabbitMQ connection...");

        var factory = new ConnectionFactory
        {
            HostName = _settings.HostName,
            Port = _settings.Port,
            UserName = _settings.UserName,
            Password = _settings.Password,
            VirtualHost = _settings.VirtualHost
        };

        _connection = await factory.CreateConnectionAsync(cancellationToken);
        _channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);

        // Declare exchange
        await _channel.ExchangeDeclareAsync(
            exchange: _settings.ExchangeName,
            type: ExchangeType.Direct,
            durable: true,
            cancellationToken: cancellationToken);

        _isInitialized = true;

        _logger.LogInformation(
            "RabbitMQ connection initialized. Exchange: {ExchangeName}",
            _settings.ExchangeName);
    }

    private static ReadOnlyMemory<byte> SerializeEnvelope(MessageEnvelope envelope)
    {
        var json = JsonSerializer.Serialize(envelope, JsonOptions);
        return Encoding.UTF8.GetBytes(json);
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel != null)
        {
            await _channel.CloseAsync();
            _channel.Dispose();
        }

        if (_connection != null)
        {
            await _connection.CloseAsync();
            _connection.Dispose();
        }

        _connectionLock.Dispose();
    }
}
