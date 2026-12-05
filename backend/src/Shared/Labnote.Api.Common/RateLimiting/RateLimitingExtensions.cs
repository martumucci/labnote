using System.Threading.RateLimiting;
using Labnote.Api.Common.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Labnote.Api.Common.RateLimiting;

public static class RateLimitingExtensions
{
    // The window moves forward in steps of a sixth of its length, so a burst is forgotten gradually
    // instead of all at once when a fixed window would reset.
    private const int SegmentsPerWindow = 6;

    /// <summary>
    /// Registers the given policies, each a sliding window whose limits come from the "RateLimiting"
    /// configuration section. A request over its limit is answered at once with 429; none are queued.
    /// Endpoints opt in with <c>[EnableRateLimiting(name)]</c>, and the pipeline needs <c>UseRateLimiter</c>
    /// after <c>UseAuthentication</c>, so per-user policies see the validated user.
    /// </summary>
    public static IServiceCollection AddRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration,
        params RateLimitPolicy[] policies)
    {
        services.AddOptions<RateLimitingOptions>()
            .Bind(configuration.GetSection(RateLimitingOptions.SectionName))
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<RateLimitingOptions>>(
            new RateLimitingOptionsValidator([.. policies.Select(policy => policy.Name)]));

        services.AddSingleton<RateLimitRejectionHandler>();

        services.AddRateLimiter(_ => { });

        services
            .AddOptions<RateLimiterOptions>()
            .Configure<IOptions<RateLimitingOptions>, RateLimitRejectionHandler>((limiter, options, rejectionHandler) =>
            {
                limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                limiter.OnRejected = rejectionHandler.HandleAsync;

                foreach (var policy in policies)
                {
                    var limits = options.Value.Policies[policy.Name];

                    limiter.AddPolicy(policy.Name, httpContext => RateLimitPartition.GetSlidingWindowLimiter(
                        GetPartitionKey(httpContext, policy),
                        _ => new SlidingWindowRateLimiterOptions
                        {
                            PermitLimit = limits.PermitLimit,
                            Window = TimeSpan.FromSeconds(limits.WindowSeconds),
                            SegmentsPerWindow = SegmentsPerWindow,
                            QueueLimit = 0,
                        }));
                }
            });

        return services;
    }

    // Each policy keeps its own counters, so the same key under two policies is two separate allowances.
    private static string GetPartitionKey(HttpContext httpContext, RateLimitPolicy policy)
    {
        if (policy.IsPerUser && httpContext.User.TryGetUserId(out var userId))
        {
            return $"user:{userId}";
        }

        // The address the connection actually came from. Headers such as X-Forwarded-For are never read:
        // any client can send them, and with them pick the partition it is counted in.
        var address = httpContext.Connection.RemoteIpAddress;

        if (address is null)
        {
            return "ip:unknown";
        }

        // The same IPv4 client can arrive as 1.2.3.4 or as ::ffff:1.2.3.4, depending on the socket.
        return $"ip:{(address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address)}";
    }
}
