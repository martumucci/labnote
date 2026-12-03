using Labnote.Application.Abstractions;
using Labnote.Application.Features.Authentication.Dtos;

namespace Labnote.Application.Features.Authentication;

internal static class AuthMappings
{
    public static UserResponse ToResponse(this UserAccount user) =>
        new(user.Id, user.Email);

    public static AuthResponse ToAuthResponse(this UserAccount user, AccessToken token) =>
        new(token.Value, token.ExpiresAt, user.ToResponse());
}
