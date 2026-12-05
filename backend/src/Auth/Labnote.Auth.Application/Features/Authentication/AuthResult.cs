using Labnote.Auth.Application.Features.Authentication.Dtos;

namespace Labnote.Auth.Application.Features.Authentication;

/// <summary>
/// What a successful registration or login produces: the user and the access token issued to them.
/// This is not a response body. The caller decides how the token reaches the client, and tells the
/// client only what <see cref="ToResponse"/> returns.
/// </summary>
public sealed record AuthResult(string AccessToken, DateTimeOffset ExpiresAt, UserResponse User)
{
    /// <summary>
    /// Everything about the session except the token itself.
    /// </summary>
    public AuthResponse ToResponse() => new(ExpiresAt, User);
}
