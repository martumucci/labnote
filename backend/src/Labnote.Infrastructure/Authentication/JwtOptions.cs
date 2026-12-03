using System.ComponentModel.DataAnnotations;

namespace Labnote.Infrastructure.Authentication;

/// <summary>
/// JWT settings, bound from the "Jwt" configuration section and validated at startup.
/// The signing key is a secret: supply it through user secrets or an environment variable, never appsettings.json.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    // HMAC-SHA256 needs a key of at least 256 bits.
    public const int SigningKeyMinLength = 32;

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    [Required]
    [MinLength(SigningKeyMinLength)]
    public string SigningKey { get; init; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int ExpirationMinutes { get; init; }
}
