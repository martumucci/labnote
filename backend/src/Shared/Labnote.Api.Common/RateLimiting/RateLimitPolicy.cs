namespace Labnote.Api.Common.RateLimiting;

/// <summary>
/// A named rate limiting policy and whose requests it counts together. Its limits come from configuration.
/// </summary>
public sealed record RateLimitPolicy
{
    private RateLimitPolicy(string name, bool isPerUser)
    {
        Name = name;
        IsPerUser = isPerUser;
    }

    public string Name { get; }

    public bool IsPerUser { get; }

    /// <summary>
    /// Counts requests per client IP address. For endpoints that are called before signing in.
    /// </summary>
    public static RateLimitPolicy PerIpAddress(string name) => new(name, isPerUser: false);

    /// <summary>
    /// Counts requests per authenticated user id, wherever they come from. For endpoints that require a session.
    /// </summary>
    public static RateLimitPolicy PerUser(string name) => new(name, isPerUser: true);
}
