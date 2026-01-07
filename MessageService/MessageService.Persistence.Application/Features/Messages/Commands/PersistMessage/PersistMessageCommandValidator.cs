using FluentValidation;

namespace MessageService.Persistence.Application.Features.Messages.Commands.PersistMessage;

/// <summary>
/// Validator for PersistMessageCommand using FluentValidation.
/// </summary>
public sealed class PersistMessageCommandValidator : AbstractValidator<PersistMessageCommand>
{
    private const int MaxContentLength = 10000;

    public PersistMessageCommandValidator()
    {
        RuleFor(x => x.MessageId)
            .NotEmpty()
            .WithMessage("Message ID is required.");

        RuleFor(x => x.ConversationId)
            .NotEmpty()
            .WithMessage("Conversation ID is required.");

        RuleFor(x => x.SenderId)
            .NotEmpty()
            .WithMessage("Sender ID is required.");

        RuleFor(x => x.Content)
            .NotEmpty()
            .WithMessage("Message content is required.")
            .MaximumLength(MaxContentLength)
            .WithMessage($"Message content cannot exceed {MaxContentLength} characters.");

        RuleFor(x => x.ClientMessageId)
            .MaximumLength(100)
            .When(x => !string.IsNullOrEmpty(x.ClientMessageId))
            .WithMessage("Client message ID cannot exceed 100 characters.");
    }
}
