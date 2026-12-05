using Labnote.Auth.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Labnote.Auth.Infrastructure.Persistence;

// IdentityUserContext maps users without any role tables.
public sealed class AuthDbContext(DbContextOptions<AuthDbContext> options)
    : IdentityUserContext<ApplicationUser, Guid>(options)
{
    // The Tasks API keeps its tables in the same database, so each context records its migrations in its own table.
    public const string MigrationsHistoryTable = "__EFMigrationsHistory_Auth";

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity's own mappings go first so the configurations in this assembly can adjust them.
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(AuthDbContext).Assembly);
    }
}
