namespace Labnote.Auth.Application.Features.Authentication.Dtos;

/// <summary>
/// Tells the client who signed in and when the session ends. The access token is never part of it.
/// </summary>
public sealed record AuthResponse(DateTimeOffset ExpiresAt, UserResponse User);
