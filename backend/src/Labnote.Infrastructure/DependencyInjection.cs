using Labnote.Application.Abstractions;
using Labnote.Application.Features.Authentication;
using Labnote.Infrastructure.Authentication;
using Labnote.Infrastructure.Persistence;
using Labnote.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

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

                // Same policy as the registration validator: a minimum length and nothing else.
                options.Password.RequiredLength = AuthConstraints.PasswordMinLength;
                options.Password.RequiredUniqueChars = 1;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddEntityFrameworkStores<LabnoteDbContext>();

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<IIdentityManager, IdentityManager>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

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
