namespace Labnote.Api.Common.RateLimiting;

/// <summary>
/// The limits of an API's rate limiting policies, bound from the "RateLimiting" configuration section
/// and validated at startup. Every policy the API registers must have an entry here.
/// </summary>
public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    // Keyed by policy name.
    public Dictionary<string, RateLimitPolicyOptions> Policies { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class RateLimitPolicyOptions
{
    /// <summary>
    /// How many requests one caller may make within the window.
    /// </summary>
    public int PermitLimit { get; init; }

    public int WindowSeconds { get; init; }
}
