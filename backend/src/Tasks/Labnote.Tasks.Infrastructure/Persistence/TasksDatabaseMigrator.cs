using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Labnote.Tasks.Infrastructure.Persistence;

public static class TasksDatabaseMigrator
{
    /// <summary>
    /// Applies the Tasks API's pending migrations. For deployments where the API brings its own schema up to
    /// date as it starts; during development migrations are applied with <c>dotnet ef database update</c>.
    /// The Auth API's migrations must already be in place: tasks have a foreign key to its users table.
    /// </summary>
    public static async Task MigrateTasksDatabaseAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<TasksDbContext>().Database.MigrateAsync(cancellationToken);
    }
}
