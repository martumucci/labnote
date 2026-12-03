using FluentValidation;
using Labnote.Application.Abstractions;
using Labnote.Application.Common.Exceptions;
using Labnote.Application.Common.Validation;
using Labnote.Application.Features.Authentication.Dtos;

namespace Labnote.Application.Features.Authentication;

public sealed class AuthService(
    IIdentityManager identityManager,
    IJwtTokenGenerator tokenGenerator,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        await registerValidator.ValidateOrThrowAsync(request, cancellationToken);

        var result = await identityManager.CreateUserAsync(request.Email.Trim(), request.Password, cancellationToken);

        if (result.IsDuplicateEmail)
        {
            throw new DuplicateUserException();
        }

        if (!result.Succeeded)
        {
            throw new RequestValidationException(result.Errors);
        }

        return result.User.ToAuthResponse(tokenGenerator.Generate(result.User));
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        await loginValidator.ValidateOrThrowAsync(request, cancellationToken);

        var user = await identityManager.ValidateCredentialsAsync(request.Email.Trim(), request.Password, cancellationToken)
            ?? throw new InvalidCredentialsException();

        return user.ToAuthResponse(tokenGenerator.Generate(user));
    }

    public async Task<UserResponse> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await identityManager.FindByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User was not found.");

        return user.ToResponse();
    }
}
