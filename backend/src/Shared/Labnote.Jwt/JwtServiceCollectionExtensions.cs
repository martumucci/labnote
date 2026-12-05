using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Labnote.Jwt;

public static class JwtServiceCollectionExtensions
{
    /// <summary>
    /// Binds and validates the JWT settings. Token generation and token validation both need them,
    /// so a host may reach this more than once; they are registered only the first time.
    /// </summary>
    public static IServiceCollection AddJwtOptions(this IServiceCollection services, IConfiguration configuration)
    {
        if (services.Any(descriptor => descriptor.ServiceType == typeof(IConfigureOptions<JwtOptions>)))
        {
            return services;
        }

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }
}
