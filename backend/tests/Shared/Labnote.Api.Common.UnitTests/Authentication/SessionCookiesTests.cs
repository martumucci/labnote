using Labnote.Api.Common.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using SameSiteMode = Microsoft.Net.Http.Headers.SameSiteMode;

namespace Labnote.Api.Common.UnitTests.Authentication;

public class SessionCookiesTests
{
    private const string AccessToken = "signed.jwt.token";
    private static readonly DateTimeOffset ExpiresAt = new(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static SetCookieHeaderValue SessionCookieSetOn(HttpResponse response)
    {
        var cookie = SetCookieHeaderValue.Parse(Assert.Single(response.Headers.SetCookie));

        Assert.Equal(SessionCookies.AccessTokenName, cookie.Name.Value);

        return cookie;
    }

    // Scripts cannot read the cookie and other sites cannot make the browser send it. Secure, Path=/ and
    // no Domain are what the __Host- prefix demands: without them the browser ignores the cookie.
    private static void AssertProtected(SetCookieHeaderValue cookie)
    {
        Assert.StartsWith("__Host-", cookie.Name.Value);
        Assert.True(cookie.HttpOnly);
        Assert.True(cookie.Secure);
        Assert.Equal(SameSiteMode.Strict, cookie.SameSite);
        Assert.Equal("/", cookie.Path.Value);
        Assert.False(cookie.Domain.HasValue);
    }

    [Fact]
    public void AppendSessionCookie_AccessToken_IsStoredInProtectedCookieThatExpiresWithTheToken()
    {
        var response = new DefaultHttpContext().Response;

        response.AppendSessionCookie(AccessToken, ExpiresAt);

        var cookie = SessionCookieSetOn(response);
        Assert.Equal(AccessToken, cookie.Value.Value);
        Assert.Equal(ExpiresAt, cookie.Expires);
        AssertProtected(cookie);
    }

    [Fact]
    public void DeleteSessionCookie_AnyResponse_ExpiresCookieWithTheAttributesItWasSetWith()
    {
        var response = new DefaultHttpContext().Response;

        response.DeleteSessionCookie();

        var cookie = SessionCookieSetOn(response);
        Assert.Equal(string.Empty, cookie.Value.Value);
        Assert.True(cookie.Expires < DateTimeOffset.UtcNow);
        AssertProtected(cookie);
    }
}
