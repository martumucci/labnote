using Labnote.Application.Abstractions;
using Labnote.Application.Features.Authentication;
using Labnote.Infrastructure.Authentication;
using Labnote.Infrastructure.Persistence;
using Labnote.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Labnote.Infrastructure;

// One method per feature, mirroring the application layer: each API registers only what it hosts.
// Both share the same database, so both register LabnoteDbContext.
public static class DependencyInjection
{
    public const string ConnectionStringName = "DefaultConnection";

    public static IServiceCollection AddResearchTaskInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddPersistence(configuration);

        services.AddScoped<IResearchTaskRepository, ResearchTaskRepository>();

        return services;
    }

    public static IServiceCollection AddAuthenticationInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddPersistence(configuration);

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;

                // The user name is always the email, so Identity's user name character list must not
                // reject addresses the email rules accept.
                options.User.AllowedUserNameCharacters = string.Empty;

                // These describe the password policy to anything that reads the options. The policy itself
                // is enforced by PasswordPolicyValidator, registered below.
                options.Password.RequiredLength = AuthConstraints.PasswordMinLength;
                options.Password.RequiredUniqueChars = 1;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
            })
            .AddEntityFrameworkStores<LabnoteDbContext>();

        // Identity checks passwords against the same list of requirements as the registration validator.
        services.Replace(ServiceDescriptor.Scoped<IPasswordValidator<ApplicationUser>, PasswordPolicyValidator>());

        services.AddJwtOptions(configuration);

        // Only this host issues tokens, so only it needs a lifetime.
        services.AddOptions<JwtOptions>()
            .Validate(
                options => options.ExpirationMinutes > 0,
                $"{JwtOptions.SectionName}:{nameof(JwtOptions.ExpirationMinutes)} must be greater than zero.");

        services.AddScoped<IIdentityManager, IdentityManager>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

        return services;
    }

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

    private static void AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is not configured.");

        services.AddDbContext<LabnoteDbContext>(options => options.UseNpgsql(connectionString));
    }
}
