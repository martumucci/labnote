using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Labnote.Auth.Api.Authentication;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Reads the user id from the token's <c>sub</c> claim.
    /// </summary>
    public static bool TryGetUserId(this ClaimsPrincipal principal, out Guid userId) =>
        Guid.TryParse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub), out userId);
}
