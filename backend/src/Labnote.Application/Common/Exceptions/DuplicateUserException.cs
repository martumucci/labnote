namespace Labnote.Application.Common.Exceptions;

/// <summary>
/// Thrown when registering an email address that already belongs to a user.
/// </summary>
public sealed class DuplicateUserException()
    : Exception("A user with this email address already exists.");
