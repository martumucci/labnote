using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Labnote.Api.Common.Csrf;

internal sealed class CsrfProtectionMiddleware(
    RequestDelegate next,
    IProblemDetailsService problemDetailsService,
    ILogger<CsrfProtectionMiddleware> logger)
{
    private const string RejectionDetail =
        "Requests that change state must carry the header " +
        $"{CsrfProtection.HeaderName}: {CsrfProtection.HeaderValue}.";

    public async Task InvokeAsync(HttpContext context)
    {
        if (IsSafeMethod(context.Request.Method) || HasRequestHeader(context.Request))
        {
            await next(context);
            return;
        }

        logger.LogWarning(
            "{Method} {Path} rejected with {StatusCode}: missing or invalid {Header} header (trace {TraceId})",
            context.Request.Method,
            context.Request.Path,
            StatusCodes.Status403Forbidden,
            CsrfProtection.HeaderName,
            Activity.Current?.Id ?? context.TraceIdentifier);

        context.Response.StatusCode = StatusCodes.Status403Forbidden;

        await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = { Status = StatusCodes.Status403Forbidden, Detail = RejectionDetail },
        });
    }

    // These methods only read, so there is nothing for a forged request to change.
    private static bool IsSafeMethod(string method) =>
        HttpMethods.IsGet(method) || HttpMethods.IsHead(method)
        || HttpMethods.IsOptions(method) || HttpMethods.IsTrace(method);

    // A header sent twice arrives as "1,1" and is rejected like any other value.
    private static bool HasRequestHeader(HttpRequest request) =>
        string.Equals(request.Headers[CsrfProtection.HeaderName], CsrfProtection.HeaderValue, StringComparison.Ordinal);
}
