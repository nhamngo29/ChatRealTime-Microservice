namespace AuthService.Application.Common;

public sealed record AuthTokens(
    string AccessToken,
    string RefreshToken,
    int ExpiresInSeconds);
