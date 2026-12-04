using Labnote.Infrastructure.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Labnote.Infrastructure.UnitTests.Authentication;

// The JWT settings are validated when they are first read; these tests read them from a container
// that is only built, never started, so no database or host is involved.
public class JwtOptionsValidationTests
{
    private const string IssuerKey = "Jwt:Issuer";
    private const string AudienceKey = "Jwt:Audience";
    private const string SigningKeyKey = "Jwt:SigningKey";
    private const string ExpirationMinutesKey = "Jwt:ExpirationMinutes";

    private static Dictionary<string, string?> ValidSettings() => new()
    {
        ["ConnectionStrings:DefaultConnection"] = "Host=never-contacted.invalid;Database=none",
        [IssuerKey] = "labnote-auth",
        [AudienceKey] = "labnote-api",
        [SigningKeyKey] = new string('k', JwtOptions.SigningKeyMinLength),
        [ExpirationMinutesKey] = "60",
    };

    private static JwtOptions ReadJwtOptions(
        Dictionary<string, string?> settings,
        Action<IServiceCollection, IConfiguration> register)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        register(services, configuration);

        using var provider = services.BuildServiceProvider();

        return provider.GetRequiredService<IOptions<JwtOptions>>().Value;
    }

    [Fact]
    public void AddJwtOptions_ValidSettingsWithSigningKeyAtMinimumLength_BindsThem()
    {
        var options = ReadJwtOptions(ValidSettings(), (services, configuration) => services.AddJwtOptions(configuration));

        Assert.Equal("labnote-auth", options.Issuer);
        Assert.Equal("labnote-api", options.Audience);
        Assert.Equal(JwtOptions.SigningKeyMinLength, options.SigningKey.Length);
        Assert.Equal(60, options.ExpirationMinutes);
    }

    public static TheoryData<string, string?, string> InvalidSettings => new()
    {
        { IssuerKey, null, nameof(JwtOptions.Issuer) },
        { AudienceKey, null, nameof(JwtOptions.Audience) },
        { SigningKeyKey, null, nameof(JwtOptions.SigningKey) },
        { SigningKeyKey, new string('k', JwtOptions.SigningKeyMinLength - 1), nameof(JwtOptions.SigningKey) },
    };

    [Theory]
    [MemberData(nameof(InvalidSettings))]
    public void AddJwtOptions_MissingSettingOrShortSigningKey_FailsValidationForThatSetting(
        string key,
        string? value,
        string invalidOption)
    {
        var settings = ValidSettings();
        settings[key] = value;

        var act = () => ReadJwtOptions(settings, (services, configuration) => services.AddJwtOptions(configuration));

        var exception = Assert.Throws<OptionsValidationException>(act);
        Assert.Contains(invalidOption, Assert.Single(exception.Failures));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("0")]
    [InlineData("-5")]
    public void AddAuthenticationInfrastructure_TokenLifetimeNotPositive_FailsValidation(string? expirationMinutes)
    {
        var settings = ValidSettings();
        settings[ExpirationMinutesKey] = expirationMinutes;

        var act = () => ReadJwtOptions(
            settings,
            (services, configuration) => services.AddAuthenticationInfrastructure(configuration));

        var exception = Assert.Throws<OptionsValidationException>(act);
        Assert.Contains(nameof(JwtOptions.ExpirationMinutes), Assert.Single(exception.Failures));
    }
}
