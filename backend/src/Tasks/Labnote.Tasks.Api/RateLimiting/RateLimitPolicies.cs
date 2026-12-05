namespace Labnote.Tasks.Api.RateLimiting;

// Each name is also the policy's key under "RateLimiting:Policies" in appsettings.json.
public static class RateLimitPolicies
{
    public const string Tasks = "Tasks";
}
