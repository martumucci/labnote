using Labnote.SharedKernel.Exceptions;

namespace Labnote.Auth.Application.Exceptions;

/// <summary>
/// Thrown when registering an email address that already belongs to a user.
/// </summary>
public sealed class DuplicateUserException()
    : ConflictException("A user with this email address already exists.");
