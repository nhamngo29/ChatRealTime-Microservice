using AuthService.Application.Common;
using MediatR;

namespace AuthService.Application.Features.Auth.Commands.RegisterUser;

public sealed record RegisterUserCommand(
    string Email,
    string Username,
    string Password,
    string FullName,
    DateOnly Birthday) : IRequest<Result<RegisterUserResponse>>;

public sealed record RegisterUserResponse(
    Guid UserId,
    string Email,
    string Username);
