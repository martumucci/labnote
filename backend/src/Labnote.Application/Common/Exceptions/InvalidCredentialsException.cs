namespace Labnote.Application.Common.Exceptions;

/// <summary>
/// Thrown when a login attempt fails. The message never says whether the email or the password was wrong.
/// </summary>
public sealed class InvalidCredentialsException()
    : Exception("Invalid email or password.");
