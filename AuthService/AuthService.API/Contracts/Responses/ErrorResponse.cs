namespace AuthService.API.Contracts.Responses;

public sealed record ErrorResponse(
    string Error,
    string? ErrorCode = null,
    IDictionary<string, string[]>? ValidationErrors = null);
