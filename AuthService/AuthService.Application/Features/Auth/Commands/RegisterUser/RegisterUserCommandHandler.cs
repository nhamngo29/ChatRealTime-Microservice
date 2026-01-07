using AuthService.Application.Common;
using AuthService.Application.Interfaces;
using AuthService.Domain.Entities;
using MediatR;

namespace AuthService.Application.Features.Auth.Commands.RegisterUser;

public sealed class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, Result<RegisterUserResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;

    public RegisterUserCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<Result<RegisterUserResponse>> Handle(
        RegisterUserCommand request,
        CancellationToken cancellationToken)
    {
        // Check email uniqueness
        if (await _userRepository.ExistsByEmailAsync(request.Email, cancellationToken))
        {
            return Result<RegisterUserResponse>.Failure(
                "A user with this email already exists.",
                "EMAIL_ALREADY_EXISTS");
        }

        // Check username uniqueness
        if (await _userRepository.ExistsByUsernameAsync(request.Username, cancellationToken))
        {
            return Result<RegisterUserResponse>.Failure(
                "A user with this username already exists.",
                "USERNAME_ALREADY_EXISTS");
        }

        // Hash password
        var passwordHash = _passwordHasher.Hash(request.Password);

        // Create user
        var user = User.Create(
            email: request.Email,
            username: request.Username,
            passwordHash: passwordHash,
            fullName: request.FullName,
            birthday: request.Birthday);

        // Persist user
        await _userRepository.AddAsync(user, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        return Result<RegisterUserResponse>.Success(new RegisterUserResponse(
            UserId: user.Id,
            Email: user.Email,
            Username: user.Username));
    }
}
