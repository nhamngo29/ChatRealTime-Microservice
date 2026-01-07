namespace AuthService.API.Contracts.Requests;

public sealed record RefreshTokenRequest(
    string RefreshToken,
    string DeviceId);
