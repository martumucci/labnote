using Labnote.Auth.Application.Abstractions;
using Labnote.Auth.Application.Features.Authentication.Dtos;
using Labnote.Auth.Domain;

namespace Labnote.Auth.Application.Features.Authentication;

internal static class AuthMappings
{
    public static UserResponse ToResponse(this UserAccount user) =>
        new(user.Id, user.Email);

    public static AuthResult ToAuthResult(this UserAccount user, AccessToken token) =>
        new(token.Value, token.ExpiresAt, user.ToResponse());
}
