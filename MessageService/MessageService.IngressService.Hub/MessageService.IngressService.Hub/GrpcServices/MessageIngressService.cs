using Grpc.Core;
using MessageService.Contracts.Messages;
using MessageService.IngressService.Hub.Protos;
using MessageService.IngressService.Hub.Services;

namespace MessageService.IngressService.Hub.GrpcServices;

/// <summary>
/// gRPC service implementation for message ingestion.
/// Receives messages from the Gateway and publishes them to RabbitMQ.
/// </summary>
public sealed class MessageIngressService : MessageIngress.MessageIngressBase
{
    private readonly IMessagePublisher _messagePublisher;
    private readonly ILogger<MessageIngressService> _logger;

    public MessageIngressService(
        IMessagePublisher messagePublisher,
        ILogger<MessageIngressService> logger)
    {
        _messagePublisher = messagePublisher;
        _logger = logger;
    }

    public override async Task<PublishMessageResponse> PublishMessage(
        PublishMessageRequest request,
        ServerCallContext context)
    {
        _logger.LogDebug(
            "Received PublishMessage request. ConversationId: {ConversationId}, SenderId: {SenderId}",
            request.ConversationId,
            request.SenderId);

        // Validate required fields
        var validationError = ValidateRequest(request);
        if (validationError != null)
        {
            _logger.LogWarning("Validation failed: {Error}", validationError);
            return new PublishMessageResponse
            {
                Success = false,
                ErrorMessage = validationError,
                ErrorCode = "VALIDATION_ERROR"
            };
        }

        // Generate message ID if not provided
        var messageId = string.IsNullOrEmpty(request.MessageId)
            ? Guid.NewGuid()
            : Guid.Parse(request.MessageId);

        // Map request to envelope
        var envelope = MapToEnvelope(request, messageId);

        // Publish to RabbitMQ
        var success = await _messagePublisher.PublishAsync(envelope, context.CancellationToken);

        if (success)
        {
            _logger.LogInformation(
                "Message published successfully. MessageId: {MessageId}, ConversationId: {ConversationId}",
                messageId,
                envelope.ConversationId);

            return new PublishMessageResponse
            {
                Success = true,
                MessageId = messageId.ToString()
            };
        }
        else
        {
            _logger.LogError(
                "Failed to publish message. MessageId: {MessageId}, ConversationId: {ConversationId}",
                messageId,
                envelope.ConversationId);

            return new PublishMessageResponse
            {
                Success = false,
                MessageId = messageId.ToString(),
                ErrorMessage = "Failed to publish message to queue.",
                ErrorCode = "PUBLISH_FAILED"
            };
        }
    }

    public override async Task<PublishMessageBatchResponse> PublishMessageBatch(
        PublishMessageBatchRequest request,
        ServerCallContext context)
    {
        _logger.LogDebug("Received PublishMessageBatch request. Count: {Count}", request.Messages.Count);

        if (request.Messages.Count == 0)
        {
            return new PublishMessageBatchResponse
            {
                Success = true,
                PublishedCount = 0,
                FailedCount = 0
            };
        }

        var envelopes = new List<MessageEnvelope>();
        var validationErrors = new List<(int Index, string Error)>();

        for (int i = 0; i < request.Messages.Count; i++)
        {
            var msg = request.Messages[i];
            var error = ValidateRequest(msg);
            if (error != null)
            {
                validationErrors.Add((i, error));
                continue;
            }

            var messageId = string.IsNullOrEmpty(msg.MessageId)
                ? Guid.NewGuid()
                : Guid.Parse(msg.MessageId);

            envelopes.Add(MapToEnvelope(msg, messageId));
        }

        var response = new PublishMessageBatchResponse();

        // Add validation failures
        foreach (var (index, error) in validationErrors)
        {
            var msg = request.Messages[index];
            response.Results.Add(new PublishMessageResult
            {
                MessageId = msg.MessageId,
                Success = false,
                ErrorMessage = error
            });
        }

        // Publish valid messages
        if (envelopes.Count > 0)
        {
            var publishResults = await _messagePublisher.PublishBatchAsync(envelopes, context.CancellationToken);

            foreach (var (envelope, success, error) in publishResults)
            {
                response.Results.Add(new PublishMessageResult
                {
                    MessageId = envelope.MessageId.ToString(),
                    Success = success,
                    ErrorMessage = error ?? string.Empty
                });
            }
        }

        response.PublishedCount = response.Results.Count(r => r.Success);
        response.FailedCount = response.Results.Count(r => !r.Success);
        response.Success = response.FailedCount == 0;

        _logger.LogInformation(
            "Batch publish completed. Published: {PublishedCount}, Failed: {FailedCount}",
            response.PublishedCount,
            response.FailedCount);

        return response;
    }

    private static string? ValidateRequest(PublishMessageRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ConversationId))
            return "Conversation ID is required.";

        if (!Guid.TryParse(request.ConversationId, out _))
            return "Conversation ID must be a valid GUID.";

        if (string.IsNullOrWhiteSpace(request.SenderId))
            return "Sender ID is required.";

        if (!Guid.TryParse(request.SenderId, out _))
            return "Sender ID must be a valid GUID.";

        if (string.IsNullOrWhiteSpace(request.Content))
            return "Message content is required.";

        if (!string.IsNullOrEmpty(request.MessageId) && !Guid.TryParse(request.MessageId, out _))
            return "Message ID must be a valid GUID.";

        return null;
    }

    private static MessageEnvelope MapToEnvelope(PublishMessageRequest request, Guid messageId)
    {
        DateTimeOffset? sentAt = null;
        if (!string.IsNullOrEmpty(request.SentAt) && DateTimeOffset.TryParse(request.SentAt, out var parsedSentAt))
        {
            sentAt = parsedSentAt;
        }

        return new MessageEnvelope
        {
            MessageId = messageId,
            ConversationId = Guid.Parse(request.ConversationId),
            SenderId = Guid.Parse(request.SenderId),
            Content = request.Content,
            ClientMessageId = string.IsNullOrEmpty(request.ClientMessageId) ? null : request.ClientMessageId,
            SentAt = sentAt,
            CorrelationId = string.IsNullOrEmpty(request.CorrelationId) ? null : request.CorrelationId,
            TraceId = string.IsNullOrEmpty(request.TraceId) ? null : request.TraceId,
            Metadata = request.Metadata.Count > 0
                ? request.Metadata.ToDictionary(x => x.Key, x => x.Value)
                : null
        };
    }
}
