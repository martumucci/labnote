using FluentValidation;
using Labnote.Auth.Application.Features.Authentication;
using Labnote.Auth.Application.Features.Authentication.Dtos;
using Labnote.Auth.Application.Features.Authentication.Validators;
using Microsoft.Extensions.DependencyInjection;

namespace Labnote.Auth.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddAuthenticationFeature(this IServiceCollection services)
    {
        services.AddScoped<IValidator<RegisterRequest>, RegisterRequestValidator>();
        services.AddScoped<IValidator<LoginRequest>, LoginRequestValidator>();
        services.AddScoped<IAuthService, AuthService>();

        return services;
    }
}
