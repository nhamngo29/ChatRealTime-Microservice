namespace AuthService.API.Contracts.Requests;

public sealed record RegisterRequest(
    string Email,
    string Username,
    string Password,
    string FullName,
    DateOnly Birthday);
