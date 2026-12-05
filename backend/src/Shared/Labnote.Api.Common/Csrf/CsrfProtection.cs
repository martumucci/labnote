using Microsoft.AspNetCore.Builder;

namespace Labnote.Api.Common.Csrf;

/// <summary>
/// Every request that changes state must carry <c>X-Labnote-Request: 1</c>. A browser attaches the session
/// cookie to a request whoever caused it, but another site cannot add a custom header: an HTML form cannot
/// set one, and a script may only send one after a CORS preflight, which these APIs do not answer.
/// </summary>
public static class CsrfProtection
{
    public const string HeaderName = "X-Labnote-Request";
    public const string HeaderValue = "1";

    /// <summary>
    /// Answers 403 to every POST, PUT, PATCH and DELETE that lacks the header, whether or not the endpoint
    /// requires a session. Call it before <c>UseAuthentication</c>, so such a request is turned away
    /// before anything acts on its cookie.
    /// </summary>
    public static IApplicationBuilder UseCsrfProtection(this IApplicationBuilder app) =>
        app.UseMiddleware<CsrfProtectionMiddleware>();
}
