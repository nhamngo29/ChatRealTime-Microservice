using AuthService.Application.Common;
using MediatR;

namespace AuthService.Application.Features.Auth.Commands.RefreshToken;

public sealed record RefreshTokenCommand(
    string RefreshToken,
    string DeviceId) : IRequest<Result<RefreshTokenResponse>>;

public sealed record RefreshTokenResponse(AuthTokens Tokens);
