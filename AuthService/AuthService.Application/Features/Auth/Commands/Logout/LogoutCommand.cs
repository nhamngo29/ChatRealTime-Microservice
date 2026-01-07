using AuthService.Application.Common;
using MediatR;

namespace AuthService.Application.Features.Auth.Commands.Logout;

public sealed record LogoutCommand(
    Guid UserId,
    string DeviceId) : IRequest<Result>;
