using System.Security.Claims;
using AuthService.API.Contracts.Requests;
using AuthService.Application.Features.Auth.Commands.Login;
using AuthService.Application.Features.Auth.Commands.Logout;
using AuthService.Application.Features.Auth.Commands.RefreshToken;
using AuthService.Application.Features.Auth.Commands.RegisterUser;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ApiResponses = AuthService.API.Contracts.Responses;

namespace AuthService.API.Controllers;

[ApiController]
[Route("auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuthController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Register a new user
    /// </summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(ApiResponses.RegisterResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponses.ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponses.ErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var command = new RegisterUserCommand(
            Email: request.Email,
            Username: request.Username,
            Password: request.Password,
            FullName: request.FullName,
            Birthday: request.Birthday);

        var result = await _mediator.Send(command, cancellationToken);

        if (!result.IsSuccess)
        {
            return result.ErrorCode switch
            {
                "EMAIL_ALREADY_EXISTS" or "USERNAME_ALREADY_EXISTS" 
                    => Conflict(new ApiResponses.ErrorResponse(result.Error!, result.ErrorCode)),
                _ => BadRequest(new ApiResponses.ErrorResponse(result.Error!, result.ErrorCode))
            };
        }

        var response = new ApiResponses.RegisterResponse(
            UserId: result.Value!.UserId,
            Email: result.Value.Email,
            Username: result.Value.Username);

        return CreatedAtAction(nameof(Register), new { id = response.UserId }, response);
    }

    /// <summary>
    /// Login with email/username and password
    /// </summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponses.LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponses.ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponses.ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var command = new LoginCommand(
            EmailOrUsername: request.EmailOrUsername,
            Password: request.Password,
            DeviceId: request.DeviceId);

        var result = await _mediator.Send(command, cancellationToken);

        if (!result.IsSuccess)
        {
            return result.ErrorCode switch
            {
                "INVALID_CREDENTIALS" => Unauthorized(new ApiResponses.ErrorResponse(result.Error!, result.ErrorCode)),
                "ACCOUNT_DEACTIVATED" => Unauthorized(new ApiResponses.ErrorResponse(result.Error!, result.ErrorCode)),
                _ => BadRequest(new ApiResponses.ErrorResponse(result.Error!, result.ErrorCode))
            };
        }

        var response = new ApiResponses.LoginResponse(
            UserId: result.Value!.UserId,
            Email: result.Value.Email,
            Username: result.Value.Username,
            Tokens: new ApiResponses.TokenResponse(
                AccessToken: result.Value.Tokens.AccessToken,
                RefreshToken: result.Value.Tokens.RefreshToken,
                ExpiresInSeconds: result.Value.Tokens.ExpiresInSeconds));

        return Ok(response);
    }

    /// <summary>
    /// Refresh access token using refresh token
    /// </summary>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(ApiResponses.RefreshTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponses.ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponses.ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> RefreshToken(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var command = new Application.Features.Auth.Commands.RefreshToken.RefreshTokenCommand(
            RefreshToken: request.RefreshToken,
            DeviceId: request.DeviceId);

        var result = await _mediator.Send(command, cancellationToken);

        if (!result.IsSuccess)
        {
            return result.ErrorCode switch
            {
                "INVALID_REFRESH_TOKEN" or "DEVICE_MISMATCH" or "REFRESH_TOKEN_EXPIRED" or "USER_NOT_FOUND"
                    => Unauthorized(new ApiResponses.ErrorResponse(result.Error!, result.ErrorCode)),
                _ => BadRequest(new ApiResponses.ErrorResponse(result.Error!, result.ErrorCode))
            };
        }

        var response = new ApiResponses.RefreshTokenResponse(
            Tokens: new ApiResponses.TokenResponse(
                AccessToken: result.Value!.Tokens.AccessToken,
                RefreshToken: result.Value.Tokens.RefreshToken,
                ExpiresInSeconds: result.Value.Tokens.ExpiresInSeconds));

        return Ok(response);
    }

    /// <summary>
    /// Logout from current device/session
    /// </summary>
    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiResponses.ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequest request,
        CancellationToken cancellationToken)
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier) 
            ?? User.FindFirstValue("sub");

        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new ApiResponses.ErrorResponse("Invalid token.", "INVALID_TOKEN"));
        }

        var command = new LogoutCommand(
            UserId: userId,
            DeviceId: request.DeviceId);

        var result = await _mediator.Send(command, cancellationToken);

        if (!result.IsSuccess)
        {
            return BadRequest(new ApiResponses.ErrorResponse(result.Error!, result.ErrorCode));
        }

        return NoContent();
    }
}
