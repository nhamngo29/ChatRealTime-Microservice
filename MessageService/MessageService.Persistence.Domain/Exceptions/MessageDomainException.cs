namespace MessageService.Persistence.Domain.Entities;

/// <summary>
/// Domain exception for message-related validation and business rule violations.
/// </summary>
public sealed class MessageDomainException : Exception
{
    public MessageDomainException(string message) : base(message)
    {
    }

    public MessageDomainException(string message, Exception innerException) 
        : base(message, innerException)
    {
    }
}
