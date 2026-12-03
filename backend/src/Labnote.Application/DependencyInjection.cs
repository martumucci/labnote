using FluentValidation;
using Labnote.Application.Features.Authentication;
using Labnote.Application.Features.Authentication.Dtos;
using Labnote.Application.Features.Authentication.Validators;
using Labnote.Application.Features.ResearchTasks;
using Labnote.Application.Features.ResearchTasks.Dtos;
using Labnote.Application.Features.ResearchTasks.Validators;
using Microsoft.Extensions.DependencyInjection;

namespace Labnote.Application;

// One method per feature: each API registers only what it hosts, so the container never holds a service
// whose infrastructure dependencies that API does not provide.
public static class DependencyInjection
{
    public static IServiceCollection AddResearchTaskFeature(this IServiceCollection services)
    {
        services.AddScoped<IValidator<CreateResearchTaskRequest>, CreateResearchTaskRequestValidator>();
        services.AddScoped<IValidator<UpdateResearchTaskRequest>, UpdateResearchTaskRequestValidator>();
        services.AddScoped<IResearchTaskService, ResearchTaskService>();

        return services;
    }

    public static IServiceCollection AddAuthenticationFeature(this IServiceCollection services)
    {
        services.AddScoped<IValidator<RegisterRequest>, RegisterRequestValidator>();
        services.AddScoped<IValidator<LoginRequest>, LoginRequestValidator>();
        services.AddScoped<IAuthService, AuthService>();

        return services;
    }
}
