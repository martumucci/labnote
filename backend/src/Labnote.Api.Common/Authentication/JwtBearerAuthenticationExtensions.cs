using Labnote.Infrastructure;
using Labnote.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Labnote.Api.Common.Authentication;

public static class JwtBearerAuthenticationExtensions
{
    /// <summary>
    /// Authenticates requests with the access token the Auth API issued, read from the session cookie:
    /// issuer, audience, signature and expiry are all checked against the "Jwt" configuration section.
    /// </summary>
    public static IServiceCollection AddJwtBearerAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddJwtOptions(configuration);

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        // Validation is built from the same JwtOptions, algorithm and key the token generator signs with.
        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;

                // Keep claim names as issued ("sub", "email") instead of remapping them to legacy URIs.
                bearer.MapInboundClaims = false;

                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = jwt.CreateSigningKey(),
                    ValidAlgorithms = [JwtOptions.SigningAlgorithm],
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    RequireSignedTokens = true,
                    // The default tolerance is 5 minutes, which would stretch a 60-minute token to 65.
                    ClockSkew = TimeSpan.FromSeconds(30),
                };

                bearer.Events = new JwtBearerEvents
                {
                    // The token arrives in the session cookie and nowhere else: a request without the
                    // cookie is anonymous, even if it carries a token in an Authorization header.
                    OnMessageReceived = context =>
                    {
                        if (context.Request.Cookies.TryGetValue(SessionCookies.AccessTokenName, out var token)
                            && !string.IsNullOrEmpty(token))
                        {
                            context.Token = token;
                        }
                        else
                        {
                            context.NoResult();
                        }

                        return Task.CompletedTask;
                    },

                    // Every endpoint acts on behalf of a user, so a token without a user id is not accepted.
                    OnTokenValidated = context =>
                    {
                        if (context.Principal is null || !context.Principal.TryGetUserId(out _))
                        {
                            context.Fail("The token does not identify a user.");
                        }

                        return Task.CompletedTask;
                    },
                };
            });

        services.AddAuthorization();

        return services;
    }
}
