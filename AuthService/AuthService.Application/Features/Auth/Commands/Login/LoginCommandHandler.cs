using AuthService.Application.Common;
using AuthService.Application.Interfaces;
using AuthService.Domain.ValueObjects;
using MediatR;

namespace AuthService.Application.Features.Auth.Commands.Login;

public sealed class LoginCommandHandler : IRequestHandler<LoginCommand, Result<LoginResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IRefreshTokenStore _refreshTokenStore;

    public LoginCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        IRefreshTokenStore refreshTokenStore)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _refreshTokenStore = refreshTokenStore;
    }

    public async Task<Result<LoginResponse>> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        // Find user by email or username
        var user = await _userRepository.GetByEmailOrUsernameAsync(request.EmailOrUsername, cancellationToken);

        if (user is null)
        {
            return Result<LoginResponse>.Failure(
                "Invalid credentials.",
                "INVALID_CREDENTIALS");
        }

        // Check if user is active
        if (!user.IsActive)
        {
            return Result<LoginResponse>.Failure(
                "This account has been deactivated.",
                "ACCOUNT_DEACTIVATED");
        }

        // Verify password
        if (!_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return Result<LoginResponse>.Failure(
                "Invalid credentials.",
                "INVALID_CREDENTIALS");
        }

        // Generate tokens
        var accessToken = _tokenService.GenerateAccessToken(user);
        var refreshToken = _tokenService.GenerateRefreshToken();
        var refreshTokenExpirationDays = _tokenService.GetRefreshTokenExpirationDays();
        var accessTokenExpirationMinutes = _tokenService.GetAccessTokenExpirationMinutes();

        // Store refresh token in Redis
        var refreshTokenData = new RefreshTokenData(
            Token: refreshToken,
            UserId: user.Id,
            DeviceId: request.DeviceId,
            ExpiresAt: DateTime.UtcNow.AddDays(refreshTokenExpirationDays),
            CreatedAt: DateTime.UtcNow);

        await _refreshTokenStore.StoreAsync(refreshTokenData, cancellationToken);

        var tokens = new AuthTokens(
            AccessToken: accessToken,
            RefreshToken: refreshToken,
            ExpiresInSeconds: accessTokenExpirationMinutes * 60);

        return Result<LoginResponse>.Success(new LoginResponse(
            UserId: user.Id,
            Email: user.Email,
            Username: user.Username,
            Tokens: tokens));
    }
}
