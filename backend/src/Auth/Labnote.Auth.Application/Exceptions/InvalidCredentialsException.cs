using Labnote.SharedKernel.Exceptions;

namespace Labnote.Auth.Application.Exceptions;

/// <summary>
/// Thrown when a login attempt fails. The message never says whether the email or the password was wrong.
/// </summary>
public sealed class InvalidCredentialsException()
    : UnauthorizedException("Invalid email or password.");
