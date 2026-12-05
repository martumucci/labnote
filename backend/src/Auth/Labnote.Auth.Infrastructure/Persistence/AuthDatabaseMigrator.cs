using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Labnote.Auth.Infrastructure.Persistence;

public static class AuthDatabaseMigrator
{
    /// <summary>
    /// Applies the Auth API's pending migrations. For deployments where the API brings its own schema up to
    /// date as it starts; during development migrations are applied with <c>dotnet ef database update</c>.
    /// </summary>
    public static async Task MigrateAuthDatabaseAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<AuthDbContext>().Database.MigrateAsync(cancellationToken);
    }
}
