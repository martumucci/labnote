using Microsoft.AspNetCore.Http;

namespace Labnote.Api.Common.Authentication;

/// <summary>
/// The cookie a session lives in. The Auth API sets and deletes it; both APIs read the access token from it.
/// </summary>
public static class SessionCookies
{
    /// <summary>
    /// The <c>__Host-</c> prefix makes browsers refuse the cookie unless it is Secure, has Path=/ and
    /// names no Domain, so no other host and no plain-HTTP response can set or replace it.
    /// </summary>
    public const string AccessTokenName = "__Host-access-token";

    /// <summary>
    /// Starts a session: the cookie expires when the access token does.
    /// </summary>
    public static void AppendSessionCookie(this HttpResponse response, string accessToken, DateTimeOffset expiresAt) =>
        response.Cookies.Append(AccessTokenName, accessToken, Options(expiresAt));

    /// <summary>
    /// Ends the session in the browser. A browser only deletes a cookie when told with the attributes
    /// it was set with, so this repeats them.
    /// </summary>
    public static void DeleteSessionCookie(this HttpResponse response) =>
        response.Cookies.Delete(AccessTokenName, Options());

    // Scripts cannot read the cookie, it is never sent over plain HTTP or with a request from another
    // site, and with no Domain it belongs to the exact host that set it.
    private static CookieOptions Options(DateTimeOffset? expires = null) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/",
        Expires = expires,
    };
}
