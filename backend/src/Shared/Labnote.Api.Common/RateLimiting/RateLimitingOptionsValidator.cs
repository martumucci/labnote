using Microsoft.Extensions.Options;

namespace Labnote.Api.Common.RateLimiting;

/// <summary>
/// Checks that every policy the API registers has usable limits, and that nothing else is configured:
/// an entry no policy reads is most likely a misspelled name.
/// </summary>
internal sealed class RateLimitingOptionsValidator(IReadOnlyCollection<string> policyNames)
    : IValidateOptions<RateLimitingOptions>
{
    private const string PoliciesPath = $"{RateLimitingOptions.SectionName}:{nameof(RateLimitingOptions.Policies)}";

    public ValidateOptionsResult Validate(string? name, RateLimitingOptions options)
    {
        var failures = new List<string>();

        foreach (var policyName in policyNames)
        {
            if (!options.Policies.TryGetValue(policyName, out var policy))
            {
                failures.Add($"{PoliciesPath}:{policyName} is not configured.");
                continue;
            }

            if (policy.PermitLimit <= 0)
            {
                failures.Add(
                    $"{PoliciesPath}:{policyName}:{nameof(RateLimitPolicyOptions.PermitLimit)} must be greater than zero.");
            }

            if (policy.WindowSeconds <= 0)
            {
                failures.Add(
                    $"{PoliciesPath}:{policyName}:{nameof(RateLimitPolicyOptions.WindowSeconds)} must be greater than zero.");
            }
        }

        foreach (var configuredName in options.Policies.Keys.Except(policyNames, StringComparer.OrdinalIgnoreCase))
        {
            failures.Add($"{PoliciesPath}:{configuredName} is configured, but this API has no policy with that name.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
