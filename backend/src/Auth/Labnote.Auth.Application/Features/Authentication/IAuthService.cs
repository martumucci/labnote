using Labnote.Auth.Application.Exceptions;
using Labnote.SharedKernel.Exceptions;
using Labnote.Auth.Application.Features.Authentication.Dtos;

namespace Labnote.Auth.Application.Features.Authentication;

public interface IAuthService
{
    /// <summary>
    /// Registers a user and signs them in.
    /// </summary>
    /// <exception cref="RequestValidationException">The request is invalid or the identity store rejected it.</exception>
    /// <exception cref="DuplicateUserException">The email address is already registered.</exception>
    Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);

    /// <exception cref="RequestValidationException">The request is invalid.</exception>
    /// <exception cref="InvalidCredentialsException">The email or password is wrong.</exception>
    Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

    /// <exception cref="NotFoundException">No user exists with this id.</exception>
    Task<UserResponse> GetCurrentUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
