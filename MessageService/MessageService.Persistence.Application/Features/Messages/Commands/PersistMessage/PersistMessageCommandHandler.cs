using MediatR;
using Microsoft.Extensions.Logging;
using MessageService.Persistence.Application.Common;
using MessageService.Persistence.Application.Interfaces;
using MessageService.Persistence.Domain.Entities;

namespace MessageService.Persistence.Application.Features.Messages.Commands.PersistMessage;

/// <summary>
/// Handler for PersistMessageCommand. Validates and persists messages to the data store.
/// </summary>
public sealed class PersistMessageCommandHandler : IRequestHandler<PersistMessageCommand, Result>
{
    private readonly IMessageRepository _messageRepository;
    private readonly ILogger<PersistMessageCommandHandler> _logger;

    public PersistMessageCommandHandler(
        IMessageRepository messageRepository,
        ILogger<PersistMessageCommandHandler> logger)
    {
        _messageRepository = messageRepository;
        _logger = logger;
    }

    public async Task<Result> Handle(PersistMessageCommand request, CancellationToken cancellationToken)
    {
        _logger.LogDebug(
            "Processing PersistMessageCommand for MessageId: {MessageId}, ConversationId: {ConversationId}",
            request.MessageId,
            request.ConversationId);

        // Check for duplicate message (idempotency)
        if (!string.IsNullOrEmpty(request.ClientMessageId))
        {
            var isDuplicate = await _messageRepository.ExistsByClientMessageIdAsync(
                request.ClientMessageId,
                request.ConversationId,
                cancellationToken);

            if (isDuplicate)
            {
                _logger.LogInformation(
                    "Duplicate message detected. ClientMessageId: {ClientMessageId}, ConversationId: {ConversationId}",
                    request.ClientMessageId,
                    request.ConversationId);

                return Result.Success(); // Idempotent - return success for duplicates
            }
        }

        try
        {
            var message = Message.Create(
                id: request.MessageId,
                conversationId: request.ConversationId,
                senderId: request.SenderId,
                content: request.Content,
                clientMessageId: request.ClientMessageId,
                sentAt: request.SentAt,
                metadata: request.Metadata);

            await _messageRepository.SaveAsync(message, cancellationToken);

            _logger.LogInformation(
                "Message persisted successfully. MessageId: {MessageId}, ConversationId: {ConversationId}",
                request.MessageId,
                request.ConversationId);

            return Result.Success();
        }
        catch (MessageDomainException ex)
        {
            _logger.LogWarning(
                ex,
                "Domain validation failed for MessageId: {MessageId}. Error: {Error}",
                request.MessageId,
                ex.Message);

            return Result.Failure(ex.Message, "DOMAIN_VALIDATION_ERROR");
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to persist message. MessageId: {MessageId}, ConversationId: {ConversationId}",
                request.MessageId,
                request.ConversationId);

            return Result.Failure("Failed to persist message.", "PERSISTENCE_ERROR");
        }
    }
}
