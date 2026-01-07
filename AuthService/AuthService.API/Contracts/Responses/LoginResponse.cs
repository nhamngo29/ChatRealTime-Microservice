namespace AuthService.API.Contracts.Responses;

public sealed record LoginResponse(
    Guid UserId,
    string Email,
    string Username,
    TokenResponse Tokens);

public sealed record TokenResponse(
    string AccessToken,
    string RefreshToken,
    int ExpiresInSeconds);
