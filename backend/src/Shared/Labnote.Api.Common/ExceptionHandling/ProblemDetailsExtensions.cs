using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Labnote.Api.Common.ExceptionHandling;

public static class ProblemDetailsExtensions
{
    public static IServiceCollection AddProblemDetailsHandling(this IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        return services;
    }

    /// <summary>
    /// Answers both exceptions and bare error status codes (401, 404, 405, ...) as ProblemDetails.
    /// Call it first in the pipeline so it covers everything after it.
    /// </summary>
    public static IApplicationBuilder UseProblemDetailsHandling(this IApplicationBuilder app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        return app;
    }
}
