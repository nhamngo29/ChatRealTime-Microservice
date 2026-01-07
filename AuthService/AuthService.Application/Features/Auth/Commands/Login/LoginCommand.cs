using AuthService.Application.Common;
using MediatR;

namespace AuthService.Application.Features.Auth.Commands.Login;

public sealed record LoginCommand(
    string EmailOrUsername,
    string Password,
    string DeviceId) : IRequest<Result<LoginResponse>>;

public sealed record LoginResponse(
    Guid UserId,
    string Email,
    string Username,
    AuthTokens Tokens);
