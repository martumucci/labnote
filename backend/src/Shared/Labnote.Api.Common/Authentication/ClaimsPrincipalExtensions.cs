using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Labnote.Api.Common.Authentication;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Reads the user id from the token's <c>sub</c> claim. An empty GUID is not a user id.
    /// </summary>
    public static bool TryGetUserId(this ClaimsPrincipal principal, out Guid userId) =>
        Guid.TryParse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub), out userId)
        && userId != Guid.Empty;

    /// <summary>
    /// Returns the authenticated user's id. Bearer authentication rejects tokens without one, so this
    /// only throws when called from an endpoint that does not require authentication.
    /// </summary>
    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        principal.TryGetUserId(out var userId)
            ? userId
            : throw new InvalidOperationException("The current request has no authenticated user id.");
}
