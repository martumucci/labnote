using FluentValidation;
using Labnote.Tasks.Application.Features.ResearchTasks;
using Labnote.Tasks.Application.Features.ResearchTasks.Dtos;
using Labnote.Tasks.Application.Features.ResearchTasks.Validators;
using Microsoft.Extensions.DependencyInjection;

namespace Labnote.Tasks.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddResearchTaskFeature(this IServiceCollection services)
    {
        services.AddScoped<IValidator<CreateResearchTaskRequest>, CreateResearchTaskRequestValidator>();
        services.AddScoped<IValidator<UpdateResearchTaskRequest>, UpdateResearchTaskRequestValidator>();
        services.AddScoped<IResearchTaskService, ResearchTaskService>();

        return services;
    }
}
