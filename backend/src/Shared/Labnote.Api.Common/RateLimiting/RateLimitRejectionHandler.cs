using System.Diagnostics;
using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Labnote.Api.Common.RateLimiting;

/// <summary>
/// Answers a request that went over its limit with 429, a Retry-After header and ProblemDetails.
/// </summary>
internal sealed class RateLimitRejectionHandler(
    IOptions<RateLimitingOptions> options,
    IProblemDetailsService problemDetailsService,
    ILogger<RateLimitRejectionHandler> logger)
{
    private const string RejectionDetail = "Too many requests. Wait a moment before trying again.";

    public async ValueTask HandleAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var httpContext = context.HttpContext;
        var policyName = httpContext.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName;

        // The limiter does not say when it will next accept a request. A sliding window gives requests back
        // gradually, so an earlier retry may get through, but after one full window it certainly does.
        if (policyName is not null && options.Value.Policies.TryGetValue(policyName, out var policy))
        {
            httpContext.Response.Headers.RetryAfter = policy.WindowSeconds.ToString(CultureInfo.InvariantCulture);
        }

        logger.LogWarning(
            "{Method} {Path} rejected with {StatusCode}: rate limit {Policy} exceeded (trace {TraceId})",
            httpContext.Request.Method,
            httpContext.Request.Path,
            StatusCodes.Status429TooManyRequests,
            policyName,
            Activity.Current?.Id ?? httpContext.TraceIdentifier);

        httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

        await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = { Status = StatusCodes.Status429TooManyRequests, Detail = RejectionDetail },
        });
    }
}
