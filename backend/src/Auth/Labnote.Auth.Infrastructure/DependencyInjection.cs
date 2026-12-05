using Labnote.Auth.Application.Abstractions;
using Labnote.Auth.Domain;
using Labnote.Auth.Infrastructure.Authentication;
using Labnote.Auth.Infrastructure.Persistence;
using Labnote.Jwt;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Labnote.Auth.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "DefaultConnection";

    public static IServiceCollection AddAuthenticationInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is not configured.");

        services.AddDbContext<AuthDbContext>(options => options.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsHistoryTable(AuthDbContext.MigrationsHistoryTable)));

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
            .AddEntityFrameworkStores<AuthDbContext>();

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
}
