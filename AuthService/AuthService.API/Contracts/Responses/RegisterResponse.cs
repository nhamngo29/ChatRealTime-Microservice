namespace AuthService.API.Contracts.Responses;

public sealed record RegisterResponse(
    Guid UserId,
    string Email,
    string Username);
