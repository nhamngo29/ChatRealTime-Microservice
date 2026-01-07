namespace AuthService.API.Contracts.Requests;

public sealed record LoginRequest(
    string EmailOrUsername,
    string Password,
    string DeviceId);
