using AuthService.Application.Common;
using AuthService.Application.Interfaces;
using AuthService.Domain.ValueObjects;
using MediatR;

namespace AuthService.Application.Features.Auth.Commands.RefreshToken;

public sealed class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, Result<RefreshTokenResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly ITokenService _tokenService;
    private readonly IRefreshTokenStore _refreshTokenStore;

    public RefreshTokenCommandHandler(
        IUserRepository userRepository,
        ITokenService tokenService,
        IRefreshTokenStore refreshTokenStore)
    {
        _userRepository = userRepository;
        _tokenService = tokenService;
        _refreshTokenStore = refreshTokenStore;
    }

    public async Task<Result<RefreshTokenResponse>> Handle(
        RefreshTokenCommand request,
        CancellationToken cancellationToken)
    {
        // Get stored refresh token by token value
        var storedToken = await _refreshTokenStore.GetByTokenAsync(request.RefreshToken, cancellationToken);

        if (storedToken is null)
        {
            return Result<RefreshTokenResponse>.Failure(
                "Invalid refresh token.",
                "INVALID_REFRESH_TOKEN");
        }

        // Verify device ID matches
        if (storedToken.DeviceId != request.DeviceId)
        {
            return Result<RefreshTokenResponse>.Failure(
                "Invalid refresh token for this device.",
                "DEVICE_MISMATCH");
        }

        // Check if token is expired
        if (storedToken.ExpiresAt < DateTime.UtcNow)
        {
            // Remove expired token
            await _refreshTokenStore.RemoveAsync(storedToken.UserId, storedToken.DeviceId, cancellationToken);
            return Result<RefreshTokenResponse>.Failure(
                "Refresh token has expired.",
                "REFRESH_TOKEN_EXPIRED");
        }

        // Get user
        var user = await _userRepository.GetByIdAsync(storedToken.UserId, cancellationToken);

        if (user is null || !user.IsActive)
        {
            await _refreshTokenStore.RemoveAsync(storedToken.UserId, storedToken.DeviceId, cancellationToken);
            return Result<RefreshTokenResponse>.Failure(
                "User not found or account is deactivated.",
                "USER_NOT_FOUND");
        }

        // Remove old refresh token
        await _refreshTokenStore.RemoveAsync(storedToken.UserId, storedToken.DeviceId, cancellationToken);

        // Generate new tokens (token rotation)
        var newAccessToken = _tokenService.GenerateAccessToken(user);
        var newRefreshToken = _tokenService.GenerateRefreshToken();
        var refreshTokenExpirationDays = _tokenService.GetRefreshTokenExpirationDays();
        var accessTokenExpirationMinutes = _tokenService.GetAccessTokenExpirationMinutes();

        // Store new refresh token
        var newRefreshTokenData = new RefreshTokenData(
            Token: newRefreshToken,
            UserId: user.Id,
            DeviceId: request.DeviceId,
            ExpiresAt: DateTime.UtcNow.AddDays(refreshTokenExpirationDays),
            CreatedAt: DateTime.UtcNow);

        await _refreshTokenStore.StoreAsync(newRefreshTokenData, cancellationToken);

        var tokens = new AuthTokens(
            AccessToken: newAccessToken,
            RefreshToken: newRefreshToken,
            ExpiresInSeconds: accessTokenExpirationMinutes * 60);

        return Result<RefreshTokenResponse>.Success(new RefreshTokenResponse(Tokens: tokens));
    }
}
