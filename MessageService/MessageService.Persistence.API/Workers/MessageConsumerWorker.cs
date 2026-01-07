using System.Text;
using System.Text.Json;
using MediatR;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using MessageService.Contracts.Messages;
using MessageService.Persistence.API.Configuration;
using MessageService.Persistence.Application.Features.Messages.Commands.PersistMessage;

namespace MessageService.Persistence.API.Workers;

/// <summary>
/// Background service that consumes messages from RabbitMQ and persists them via MediatR.
/// </summary>
public sealed class MessageConsumerWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqSettings _settings;
    private readonly ILogger<MessageConsumerWorker> _logger;
    private IConnection? _connection;
    private IChannel? _channel;

    public MessageConsumerWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMqSettings> settings,
        ILogger<MessageConsumerWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _settings = settings.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Message Consumer Worker starting...");

        await InitializeRabbitMqAsync(stoppingToken);

        if (_channel == null)
        {
            _logger.LogError("Failed to initialize RabbitMQ channel. Worker will not consume messages.");
            return;
        }

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += async (sender, eventArgs) =>
        {
            await ProcessMessageAsync(eventArgs, stoppingToken);
        };

        await _channel.BasicConsumeAsync(
            queue: _settings.QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation(
            "Message Consumer Worker started. Listening on queue: {QueueName}",
            _settings.QueueName);

        // Keep the service running
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task InitializeRabbitMqAsync(CancellationToken cancellationToken)
    {
        try
        {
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

            // Set QoS
            await _channel.BasicQosAsync(
                prefetchSize: 0,
                prefetchCount: _settings.PrefetchCount,
                global: false,
                cancellationToken: cancellationToken);

            // Declare dead letter exchange and queue
            await _channel.ExchangeDeclareAsync(
                exchange: _settings.DeadLetterExchange,
                type: ExchangeType.Direct,
                durable: true,
                cancellationToken: cancellationToken);

            await _channel.QueueDeclareAsync(
                queue: _settings.DeadLetterQueue,
                durable: true,
                exclusive: false,
                autoDelete: false,
                cancellationToken: cancellationToken);

            await _channel.QueueBindAsync(
                queue: _settings.DeadLetterQueue,
                exchange: _settings.DeadLetterExchange,
                routingKey: _settings.RoutingKey,
                cancellationToken: cancellationToken);

            // Declare main exchange
            await _channel.ExchangeDeclareAsync(
                exchange: _settings.ExchangeName,
                type: ExchangeType.Direct,
                durable: true,
                cancellationToken: cancellationToken);

            // Declare main queue with dead letter configuration
            var queueArgs = new Dictionary<string, object?>
            {
                { "x-dead-letter-exchange", _settings.DeadLetterExchange },
                { "x-dead-letter-routing-key", _settings.RoutingKey }
            };

            await _channel.QueueDeclareAsync(
                queue: _settings.QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: queueArgs,
                cancellationToken: cancellationToken);

            await _channel.QueueBindAsync(
                queue: _settings.QueueName,
                exchange: _settings.ExchangeName,
                routingKey: _settings.RoutingKey,
                cancellationToken: cancellationToken);

            _logger.LogInformation("RabbitMQ connection and channel initialized successfully.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize RabbitMQ connection.");
            throw;
        }
    }

    private async Task ProcessMessageAsync(BasicDeliverEventArgs eventArgs, CancellationToken cancellationToken)
    {
        var messageBody = Encoding.UTF8.GetString(eventArgs.Body.Span);

        try
        {
            _logger.LogDebug("Received message from queue. DeliveryTag: {DeliveryTag}", eventArgs.DeliveryTag);

            var envelope = JsonSerializer.Deserialize<MessageEnvelope>(messageBody, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (envelope == null)
            {
                _logger.LogWarning("Failed to deserialize message. Rejecting without requeue.");
                await RejectMessageAsync(eventArgs.DeliveryTag, requeue: false, cancellationToken);
                return;
            }

            var command = new PersistMessageCommand
            {
                MessageId = envelope.MessageId,
                ConversationId = envelope.ConversationId,
                SenderId = envelope.SenderId,
                Content = envelope.Content,
                ClientMessageId = envelope.ClientMessageId,
                SentAt = envelope.SentAt,
                CorrelationId = envelope.CorrelationId,
                Metadata = envelope.Metadata
            };

            using var scope = _scopeFactory.CreateScope();
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

            var result = await mediator.Send(command, cancellationToken);

            if (result.IsSuccess)
            {
                await AcknowledgeMessageAsync(eventArgs.DeliveryTag, cancellationToken);
                _logger.LogDebug(
                    "Message processed successfully. MessageId: {MessageId}",
                    envelope.MessageId);
            }
            else
            {
                _logger.LogWarning(
                    "Message processing failed. MessageId: {MessageId}, Error: {Error}",
                    envelope.MessageId,
                    result.Error);

                // Check retry count from headers
                var retryCount = GetRetryCount(eventArgs.BasicProperties);
                if (retryCount >= _settings.MaxRetryCount)
                {
                    _logger.LogError(
                        "Max retry count exceeded for MessageId: {MessageId}. Sending to DLQ.",
                        envelope.MessageId);
                    await RejectMessageAsync(eventArgs.DeliveryTag, requeue: false, cancellationToken);
                }
                else
                {
                    await RejectMessageAsync(eventArgs.DeliveryTag, requeue: true, cancellationToken);
                }
            }
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to deserialize message. Rejecting without requeue.");
            await RejectMessageAsync(eventArgs.DeliveryTag, requeue: false, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing message. DeliveryTag: {DeliveryTag}", eventArgs.DeliveryTag);

            var retryCount = GetRetryCount(eventArgs.BasicProperties);
            var shouldRequeue = retryCount < _settings.MaxRetryCount;

            await RejectMessageAsync(eventArgs.DeliveryTag, requeue: shouldRequeue, cancellationToken);
        }
    }

    private static int GetRetryCount(IReadOnlyBasicProperties properties)
    {
        if (properties.Headers != null &&
            properties.Headers.TryGetValue("x-retry-count", out var retryCountObj) &&
            retryCountObj is int retryCount)
        {
            return retryCount;
        }

        return 0;
    }

    private async Task AcknowledgeMessageAsync(ulong deliveryTag, CancellationToken cancellationToken)
    {
        if (_channel != null)
        {
            await _channel.BasicAckAsync(deliveryTag, multiple: false, cancellationToken);
        }
    }

    private async Task RejectMessageAsync(ulong deliveryTag, bool requeue, CancellationToken cancellationToken)
    {
        if (_channel != null)
        {
            await _channel.BasicNackAsync(deliveryTag, multiple: false, requeue: requeue, cancellationToken);
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Message Consumer Worker stopping...");

        if (_channel != null)
        {
            await _channel.CloseAsync(cancellationToken);
            _channel.Dispose();
        }

        if (_connection != null)
        {
            await _connection.CloseAsync(cancellationToken);
            _connection.Dispose();
        }

        await base.StopAsync(cancellationToken);

        _logger.LogInformation("Message Consumer Worker stopped.");
    }
}
