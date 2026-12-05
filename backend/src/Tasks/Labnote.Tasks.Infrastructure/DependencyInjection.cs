using Labnote.Tasks.Application.Abstractions;
using Labnote.Tasks.Infrastructure.Persistence;
using Labnote.Tasks.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Labnote.Tasks.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "DefaultConnection";

    public static IServiceCollection AddResearchTaskInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is not configured.");

        services.AddDbContext<TasksDbContext>(options => options.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsHistoryTable(TasksDbContext.MigrationsHistoryTable)));

        services.AddScoped<IResearchTaskRepository, ResearchTaskRepository>();

        return services;
    }
}
