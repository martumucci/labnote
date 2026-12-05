namespace Labnote.Auth.Api.RateLimiting;

// Each name is also the policy's key under "RateLimiting:Policies" in appsettings.json.
public static class RateLimitPolicies
{
    public const string Register = "Register";
    public const string Login = "Login";
    public const string CurrentUser = "CurrentUser";
}
