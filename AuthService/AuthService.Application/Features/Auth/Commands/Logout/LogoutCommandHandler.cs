using AuthService.Application.Common;
using AuthService.Application.Interfaces;
using MediatR;

namespace AuthService.Application.Features.Auth.Commands.Logout;

public sealed class LogoutCommandHandler : IRequestHandler<LogoutCommand, Result>
{
    private readonly IRefreshTokenStore _refreshTokenStore;

    public LogoutCommandHandler(IRefreshTokenStore refreshTokenStore)
    {
        _refreshTokenStore = refreshTokenStore;
    }

    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        // Remove ONLY the refresh token for the current device/session
        // Other devices remain logged in
        await _refreshTokenStore.RemoveAsync(request.UserId, request.DeviceId, cancellationToken);

        return Result.Success();
    }
}
