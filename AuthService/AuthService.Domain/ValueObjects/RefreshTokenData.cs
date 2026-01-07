namespace AuthService.Domain.ValueObjects;

public sealed record RefreshTokenData(
    string Token,
    Guid UserId,
    string DeviceId,
    DateTime ExpiresAt,
    DateTime CreatedAt);
