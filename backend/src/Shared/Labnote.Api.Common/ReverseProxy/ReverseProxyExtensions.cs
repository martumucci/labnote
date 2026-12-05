using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Labnote.Api.Common.ReverseProxy;

public static class ReverseProxyExtensions
{
    public const string KnownProxiesKey = "ReverseProxy:KnownProxies";

    /// <summary>
    /// Lets the reverse proxies listed under "ReverseProxy:KnownProxies" say who the client is and whether
    /// it connected over HTTPS, through X-Forwarded-For and X-Forwarded-Proto. Those headers are believed
    /// only when the connection comes from one of the listed addresses; with none listed, which is the
    /// default, they are ignored altogether, so a client can never choose the address it is counted under.
    /// </summary>
    public static IServiceCollection AddReverseProxySupport(this IServiceCollection services, IConfiguration configuration)
    {
        var knownProxies = (configuration.GetSection(KnownProxiesKey).Get<string[]>() ?? [])
            .Select(value => IPAddress.TryParse(value, out var address)
                ? address
                : throw new InvalidOperationException($"{KnownProxiesKey} contains '{value}', which is not an IP address."))
            .ToArray();

        return services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = knownProxies.Length == 0
                ? ForwardedHeaders.None
                : ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

            // The proxy puts the client's address in the header itself, replacing whatever the client sent,
            // so exactly one entry is read.
            options.ForwardLimit = 1;

            // The framework trusts the loopback addresses by default. Only the configured proxies are trusted here.
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();

            foreach (var proxy in knownProxies)
            {
                options.KnownProxies.Add(proxy);
            }
        });
    }

    /// <summary>
    /// Applies the forwarded headers of a trusted proxy to the request. Call it first in the pipeline, so
    /// everything after it sees the real client address and scheme.
    /// </summary>
    public static IApplicationBuilder UseReverseProxySupport(this IApplicationBuilder app) =>
        app.UseForwardedHeaders();
}
