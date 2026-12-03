using System.ComponentModel.DataAnnotations;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Labnote.Infrastructure.Authentication;

/// <summary>
/// JWT settings, bound from the "Jwt" configuration section and validated at startup.
/// The signing key is a secret: supply it through user secrets or an environment variable, never appsettings.json.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    // Token generation and token validation both use this, so they cannot drift apart.
    public const string SigningAlgorithm = SecurityAlgorithms.HmacSha256;

    // HMAC-SHA256 needs a key of at least 256 bits.
    public const int SigningKeyMinLength = 32;

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    [Required]
    [MinLength(SigningKeyMinLength)]
    public string SigningKey { get; init; } = string.Empty;

    // Only the API that issues tokens needs a lifetime; it is validated where the token generator is registered.
    public int ExpirationMinutes { get; init; }

    public SymmetricSecurityKey CreateSigningKey() => new(Encoding.UTF8.GetBytes(SigningKey));
}
