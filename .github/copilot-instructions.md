# AuthService Architecture & Coding Guidelines

> **This document defines ALL mandatory coding rules and architectural guidelines for the AuthService project.**
> It MUST be followed by AI agents, human developers, and used for code reviews.

---

## Table of Contents

1. [Scope](#1-scope)
2. [Architecture Rules](#2-architecture-rules)
3. [Layer Responsibilities](#3-layer-responsibilities)
4. [CQRS + MediatR Rules](#4-cqrs--mediatr-rules)
5. [FluentValidation Rules](#5-fluentvalidation-rules)
6. [Authentication & Security Rules](#6-authentication--security-rules)
7. [Data Storage Rules](#7-data-storage-rules)
8. [SOLID & OOP Rules](#8-solid--oop-rules)
9. [Error Handling](#9-error-handling)
10. [Naming Conventions](#10-naming-conventions)
11. [Forbidden Anti-Patterns](#11-forbidden-anti-patterns)
12. [Final Rule](#12-final-rule)

---

## 1. Scope

This instruction file is the **single source of truth** for:

- ? AI Agents generating or modifying code
- ? Human developers onboarding to the project
- ? Code reviews and pull request approvals
- ? Enforcing architecture consistency across all layers

**Any code that violates these rules MUST be rejected.**

---

## 2. Architecture Rules

### 2.1 Project Structure

The solution follows **Clean Architecture** with four projects:

```
AuthService/
??? AuthService.Domain/           # Core business entities and rules
??? AuthService.Application/      # Use cases, CQRS, interfaces
??? AuthService.Infrastructure/   # External concerns (DB, Redis, JWT)
??? AuthService.API/              # HTTP boundary, controllers, DI
```

### 2.2 Dependency Rules

```
???????????????????????????????????????????????????????????????
?                        AuthService.API                       ?
?                    (References: Application, Infrastructure) ?
???????????????????????????????????????????????????????????????
                              ?
          ?????????????????????????????????????????
          ?                                       ?
???????????????????????????         ???????????????????????????
? AuthService.Application ?         ? AuthService.Infrastructure?
?   (References: Domain)  ?         ? (References: Application, ?
?                         ?         ?              Domain)      ?
???????????????????????????         ???????????????????????????
          ?                                       ?
          ?????????????????????????????????????????
                              ?
              ???????????????????????????????
              ?     AuthService.Domain      ?
              ?     (References: NOTHING)   ?
              ???????????????????????????????
```

| Project | Allowed References |
|---------|-------------------|
| `AuthService.Domain` | **NONE** |
| `AuthService.Application` | `Domain` only |
| `AuthService.Infrastructure` | `Application`, `Domain` |
| `AuthService.API` | `Application`, `Infrastructure` |

### 2.3 Strictly Forbidden Dependencies

| ? FORBIDDEN | Reason |
|--------------|--------|
| `Domain` ? `Microsoft.EntityFrameworkCore` | Domain MUST be persistence-ignorant |
| `Domain` ? `Microsoft.AspNetCore.*` | Domain MUST NOT know about HTTP |
| `Domain` ? `MediatR` | Domain contains entities, not handlers |
| `Domain` ? `FluentValidation` | Validation belongs in Application |
| `Application` ? `Infrastructure` | Application defines interfaces; Infrastructure implements |
| `Infrastructure` ? `API` | Infrastructure MUST NOT reference the HTTP layer |
| `Controllers` ? `DbContext` | Controllers delegate to MediatR; never access DB directly |

---

## 3. Layer Responsibilities

### 3.1 AuthService.Domain

**Purpose:** Contains the core business entities, value objects, and domain rules.

**Allowed Contents:**
- ? Entities (e.g., `User`)
- ? Value Objects (e.g., `RefreshTokenData`)
- ? Domain exceptions
- ? Domain constants and enums
- ? Pure business logic methods on entities

**Forbidden:**
- ? Any external package references
- ? Data annotations for persistence
- ? Framework-specific code

```csharp
// ? CORRECT: Domain entity with business logic
public sealed class User
{
    public Guid Id { get; private set; }
    public string Email { get; private set; }
    public bool IsActive { get; private set; }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}
```

### 3.2 AuthService.Application

**Purpose:** Contains all use cases implemented via CQRS pattern with MediatR.

**Allowed Contents:**
- ? Commands and Queries (immutable records)
- ? Command/Query Handlers
- ? FluentValidation Validators
- ? Interfaces (ports) for infrastructure services
- ? Pipeline Behaviors (validation, logging)
- ? DTOs and Response models
- ? `Result<T>` pattern classes

**Forbidden:**
- ? Direct references to `Infrastructure`
- ? Concrete implementations of external services
- ? Database-specific code

```csharp
// ? CORRECT: Interface defined in Application
public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(User user, CancellationToken cancellationToken = default);
}

// ? CORRECT: Command as immutable record
public sealed record LoginCommand(
    string EmailOrUsername,
    string Password,
    string DeviceId) : IRequest<Result<LoginResponse>>;
```

### 3.3 AuthService.Infrastructure

**Purpose:** Implements all external concerns and interfaces defined in Application.

**Allowed Contents:**
- ? Entity Framework Core `DbContext` and configurations
- ? Repository implementations
- ? Redis token store implementation
- ? JWT token generation service
- ? Password hashing implementation
- ? External service integrations

**Forbidden:**
- ? Business logic
- ? References to `AuthService.API`
- ? Controllers or HTTP-related code

```csharp
// ? CORRECT: Repository implementation in Infrastructure
public sealed class UserRepository : IUserRepository
{
    private readonly AuthDbContext _context;

    public UserRepository(AuthDbContext context) => _context = context;

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        => await _context.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
}
```

### 3.4 AuthService.API

**Purpose:** HTTP boundary layer that handles requests and configures dependency injection.

**Allowed Contents:**
- ? Controllers (thin, delegate to MediatR)
- ? Request/Response contracts
- ? Middleware (exception handling, authentication)
- ? Dependency Injection configuration
- ? Program.cs startup configuration

**Forbidden:**
- ? Business logic
- ? Direct database access
- ? Direct calls to Infrastructure services (use interfaces)

```csharp
// ? CORRECT: Thin controller delegating to MediatR
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;

    public AuthController(IMediator mediator) => _mediator = mediator;

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var command = new LoginCommand(request.EmailOrUsername, request.Password, request.DeviceId);
        var result = await _mediator.Send(command);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }
}
```

---

## 4. CQRS + MediatR Rules

### 4.1 Mandatory CQRS Implementation

**ALL use cases MUST be implemented via MediatR commands or queries.**

| Rule | Description |
|------|-------------|
| Commands modify state | Use for create, update, delete operations |
| Queries read state | Use for read-only operations |
| Immutable requests | Commands and Queries MUST be `record` types |
| Single handler per request | One handler class per command/query |
| Controllers delegate | Controllers MUST NOT contain business logic |

### 4.2 Required Commands

The following commands MUST exist in `AuthService.Application.Features.Auth.Commands`:

| Command | Purpose |
|---------|---------|
| `RegisterUserCommand` | Create new user account |
| `LoginCommand` | Authenticate user and issue tokens |
| `RefreshTokenCommand` | Exchange refresh token for new access token |
| `LogoutCommand` | Invalidate current session's refresh token |

### 4.3 File Organization

```
AuthService.Application/
??? Features/
    ??? Auth/
        ??? Commands/
            ??? Login/
            ?   ??? LoginCommand.cs
            ?   ??? LoginCommandHandler.cs
            ?   ??? LoginCommandValidator.cs
            ?   ??? LoginResponse.cs
            ??? RegisterUser/
            ?   ??? RegisterUserCommand.cs
            ?   ??? RegisterUserCommandHandler.cs
            ?   ??? RegisterUserCommandValidator.cs
            ?   ??? RegisterUserResponse.cs
            ??? RefreshToken/
            ?   ??? ...
            ??? Logout/
                ??? ...
```

### 4.4 Command/Handler Pattern

```csharp
// ? CORRECT: Command structure
public sealed record LoginCommand(
    string EmailOrUsername,
    string Password,
    string DeviceId) : IRequest<Result<LoginResponse>>;

// ? CORRECT: Handler structure
public sealed class LoginCommandHandler : IRequestHandler<LoginCommand, Result<LoginResponse>>
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;

    public LoginCommandHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        ITokenService tokenService)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<Result<LoginResponse>> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        // Business logic here
    }
}
```

---

## 5. FluentValidation Rules

### 5.1 Validation Architecture

| Rule | Description |
|------|-------------|
| One validator per command | Each command has exactly one validator class |
| Location | Validators MUST reside in `AuthService.Application` |
| Pipeline execution | Validation runs via `ValidationBehavior<TRequest, TResponse>` |
| No controller validation | Controllers MUST NOT perform validation |

### 5.2 Validator Structure

```csharp
// ? CORRECT: Validator in Application layer
public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.EmailOrUsername)
            .NotEmpty()
            .WithMessage("Email or username is required.");

        RuleFor(x => x.Password)
            .NotEmpty()
            .WithMessage("Password is required.");

        RuleFor(x => x.DeviceId)
            .NotEmpty()
            .WithMessage("Device ID is required.");
    }
}
```

### 5.3 ValidationBehavior Pipeline

```csharp
// ? CORRECT: Pipeline behavior for validation
public sealed class ValidationBehavior<TRequest, TResponse> 
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
        => _validators = validators;

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        // Execute all validators before handler
        var context = new ValidationContext<TRequest>(request);
        var failures = _validators
            .Select(v => v.Validate(context))
            .SelectMany(r => r.Errors)
            .Where(f => f != null)
            .ToList();

        if (failures.Count > 0)
            throw new ValidationException(failures);

        return await next();
    }
}
```

---

## 6. Authentication & Security Rules

### 6.1 Token Strategy

| Aspect | Rule |
|--------|------|
| Access Token | Short-lived JWT (15 minutes default) |
| Refresh Token | Long-lived opaque token (7 days default) |
| Storage | Access tokens: client-side only; Refresh tokens: Redis |
| Rotation | New refresh token issued on every refresh |

### 6.2 Multi-Device Support

```
User Session Model:
???????????????????????????????????????????????????
?                    User                         ?
?  ??? Device A (RefreshToken: abc123)            ?
?  ??? Device B (RefreshToken: def456)            ?
?  ??? Device C (RefreshToken: ghi789)            ?
???????????????????????????????????????????????????
```

**Rules:**
- Each device has its own refresh token
- `DeviceId` MUST be provided on login
- Logout invalidates ONLY the current device's token
- Redis key format: `refresh_token:{userId}:{deviceId}`

### 6.3 Refresh Token Flow

```
1. Client sends refresh token + device ID
2. Server validates token exists in Redis for user+device
3. Server invalidates old refresh token
4. Server generates new access + refresh tokens
5. Server stores new refresh token in Redis
6. Server returns new tokens to client
```

### 6.4 Logout Behavior

| Action | Effect |
|--------|--------|
| Logout (single device) | Remove refresh token for specific device |
| Logout (all devices) | Remove ALL refresh tokens for user |

### 6.5 JWT Configuration

```csharp
// Required JWT claims
public string GenerateAccessToken(User user)
{
    var claims = new[]
    {
        new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
        new Claim(JwtRegisteredClaimNames.Email, user.Email),
        new Claim("username", user.Username),
        new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
    };
    // ...
}
```

---

## 7. Data Storage Rules

### 7.1 PostgreSQL Rules

| Rule | Description |
|------|-------------|
| Purpose | Persistent data storage ONLY |
| Access | Via repositories implementing `IRepository` interfaces |
| Location | `AuthDbContext` in `Infrastructure` layer |
| Business Logic | NONE in database layer |

**Stored in PostgreSQL:**
- ? User accounts
- ? User profiles
- ? Audit logs (if needed)

**NOT stored in PostgreSQL:**
- ? Refresh tokens
- ? Session data
- ? Cache data

### 7.2 Redis Rules

| Rule | Description |
|------|-------------|
| Purpose | Refresh token storage ONLY |
| Access | Via `IRefreshTokenStore` interface |
| TTL | Must match refresh token expiration |
| Business Logic | NONE in token store |

**Redis Key Structure:**
```
refresh_token:{userId}:{deviceId} ? JSON(RefreshTokenData)
```

```csharp
// ? CORRECT: Redis token store interface
public interface IRefreshTokenStore
{
    Task StoreAsync(RefreshTokenData tokenData, CancellationToken cancellationToken = default);
    Task<RefreshTokenData?> GetAsync(Guid userId, string deviceId, CancellationToken cancellationToken = default);
    Task<RefreshTokenData?> GetByTokenAsync(string token, CancellationToken cancellationToken = default);
    Task RemoveAsync(Guid userId, string deviceId, CancellationToken cancellationToken = default);
    Task RemoveAllForUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
```

---

## 8. SOLID & OOP Rules

### 8.1 Single Responsibility Principle (SRP)

| ? DO | ? DON'T |
|-------|----------|
| One class = one responsibility | God classes with multiple responsibilities |
| Handlers contain use case logic only | Handlers that also validate and log |
| Controllers only handle HTTP | Controllers with business logic |

### 8.2 Open/Closed Principle (OCP)

| ? DO | ? DON'T |
|-------|----------|
| Extend via new handlers | Modify existing handlers for new features |
| Use pipeline behaviors for cross-cutting concerns | Add logging/validation inside each handler |

### 8.3 Liskov Substitution Principle (LSP)

| ? DO | ? DON'T |
|-------|----------|
| Implementations honor interface contracts | Implementations that throw `NotImplementedException` |

### 8.4 Interface Segregation Principle (ISP)

| ? DO | ? DON'T |
|-------|----------|
| Small, focused interfaces | Large interfaces with many methods |
| `IUserRepository` for user data access | `IRepository` with 50 methods |

### 8.5 Dependency Inversion Principle (DIP)

| ? DO | ? DON'T |
|-------|----------|
| Depend on abstractions | Depend on concrete implementations |
| Inject `ITokenService` | Inject `JwtTokenService` directly |
| Constructor injection | Service locator pattern |

### 8.6 Additional Rules

```csharp
// ? FORBIDDEN: Static service access
public class BadHandler
{
    public Task Handle(Command cmd)
    {
        var user = UserService.Instance.GetUser(); // ? WRONG
    }
}

// ? CORRECT: Constructor injection
public class GoodHandler
{
    private readonly IUserRepository _userRepository;

    public GoodHandler(IUserRepository userRepository)
        => _userRepository = userRepository;
}
```

---

## 9. Error Handling

### 9.1 Error Response Rules

| Rule | Description |
|------|-------------|
| No sensitive data | Never expose stack traces, connection strings, or internal details |
| Consistent format | Use `Result<T>` pattern for all handler responses |
| Error codes | Include machine-readable error codes |
| HTTP status codes | Map errors to appropriate HTTP status codes |

### 9.2 Result Pattern

```csharp
// ? CORRECT: Result pattern usage
public sealed class Result<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public string? Error { get; }
    public string? ErrorCode { get; }

    public static Result<T> Success(T value);
    public static Result<T> Failure(string error, string? errorCode = null);
}
```

### 9.3 HTTP Status Code Mapping

| Error Code | HTTP Status |
|------------|-------------|
| `INVALID_CREDENTIALS` | 401 Unauthorized |
| `ACCOUNT_DEACTIVATED` | 403 Forbidden |
| `EMAIL_ALREADY_EXISTS` | 409 Conflict |
| `VALIDATION_ERROR` | 400 Bad Request |
| `NOT_FOUND` | 404 Not Found |
| `INTERNAL_ERROR` | 500 Internal Server Error |

### 9.4 Exception Handling Middleware

```csharp
// ? CORRECT: Global exception handling in API
public class ExceptionHandlingMiddleware
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException ex)
        {
            // Return 400 with validation errors
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception");
            // Return 500 with generic message (NO stack trace)
        }
    }
}
```

### 9.5 Logging Rules

| ? DO | ? DON'T |
|-------|----------|
| Log in Infrastructure layer | Log in Domain layer |
| Log errors with context | Log sensitive data (passwords, tokens) |
| Use structured logging | Use string concatenation for logs |

---

## 10. Naming Conventions

### 10.1 Commands and Queries

| Type | Pattern | Example |
|------|---------|---------|
| Command | `{Action}{Entity}Command` | `RegisterUserCommand`, `LoginCommand` |
| Query | `Get{Entity}Query` | `GetUserByIdQuery` |
| Handler | `{Command/Query}Handler` | `LoginCommandHandler` |
| Validator | `{Command}Validator` | `LoginCommandValidator` |
| Response | `{Action}Response` | `LoginResponse` |

### 10.2 Interfaces

| Type | Pattern | Example |
|------|---------|---------|
| Repository | `I{Entity}Repository` | `IUserRepository` |
| Service | `I{Purpose}Service` | `ITokenService`, `IPasswordHasher` |
| Store | `I{Entity}Store` | `IRefreshTokenStore` |

### 10.3 Implementations

| Type | Pattern | Example |
|------|---------|---------|
| Repository | `{Entity}Repository` | `UserRepository` |
| Service | `{Technology}{Purpose}Service` | `JwtTokenService` |
| Store | `{Technology}{Entity}Store` | `RedisRefreshTokenStore` |

### 10.4 Async Methods

**ALL async methods MUST have the `Async` suffix:**

```csharp
// ? CORRECT
Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
Task StoreAsync(RefreshTokenData data, CancellationToken cancellationToken);

// ? WRONG
Task<User?> GetById(Guid id);
Task Store(RefreshTokenData data);
```

### 10.5 File Naming

| Type | File Name |
|------|-----------|
| Command | `LoginCommand.cs` |
| Handler | `LoginCommandHandler.cs` |
| Validator | `LoginCommandValidator.cs` |
| Interface | `IUserRepository.cs` |
| Implementation | `UserRepository.cs` |

---

## 11. Forbidden Anti-Patterns

### 11.1 Architecture Violations

| ? Anti-Pattern | Why It's Wrong |
|-----------------|----------------|
| Controller calling `DbContext` directly | Bypasses business logic layer |
| Application referencing Infrastructure | Violates dependency inversion |
| Business logic in API layer | Controllers should be thin |
| Validation in controllers | Use FluentValidation pipeline |
| Domain referencing any NuGet package | Domain must be pure C# |

### 11.2 Code Smells

| ? Anti-Pattern | ? Correct Approach |
|-----------------|---------------------|
| God classes | Split into focused classes |
| Static service access | Use dependency injection |
| Service locator pattern | Use constructor injection |
| `new` keyword for services | Inject via DI container |
| Hard-coded configuration | Use `IOptions<T>` pattern |

### 11.3 Security Anti-Patterns

| ? Anti-Pattern | Risk |
|-----------------|------|
| Storing passwords in plain text | Credential theft |
| JWT secret in code | Secret exposure |
| Refresh tokens in database | Performance, security |
| No token rotation | Replay attacks |
| Exposing stack traces | Information disclosure |

### 11.4 Database Anti-Patterns

| ? Anti-Pattern | Why It's Wrong |
|-----------------|----------------|
| Shared database across services | Tight coupling |
| Business logic in stored procedures | Untestable, hidden logic |
| Direct SQL in handlers | Bypass repository pattern |
| No connection pooling | Performance issues |

---

## 12. Final Rule

> ?? **CRITICAL: MERGE GATE REQUIREMENT**
>
> **If a change violates Clean Architecture, CQRS, or SOLID principles, it MUST NOT be merged.**
>
> This rule applies to:
> - All pull requests
> - All AI-generated code
> - All hotfixes and emergency changes
>
> **No exceptions. No "temporary" violations. No technical debt intentionally introduced.**

### Checklist Before Merge

- [ ] Domain has ZERO external dependencies
- [ ] Application does NOT reference Infrastructure
- [ ] Controllers only call MediatR
- [ ] Every command has a validator
- [ ] All async methods end with `Async`
- [ ] No business logic in API layer
- [ ] No sensitive data in error responses
- [ ] Refresh tokens stored in Redis only
- [ ] All dependencies injected via constructor

---

*Last updated: 2025*
*Applies to: AuthService (.NET 10, Clean Architecture, CQRS)*
