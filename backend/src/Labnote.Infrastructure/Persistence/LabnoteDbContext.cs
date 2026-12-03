using Labnote.Domain.Entities;
using Labnote.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Labnote.Infrastructure.Persistence;

// IdentityUserContext maps users without any role tables.
public sealed class LabnoteDbContext(DbContextOptions<LabnoteDbContext> options)
    : IdentityUserContext<ApplicationUser, Guid>(options)
{
    public DbSet<ResearchTask> ResearchTasks => Set<ResearchTask>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity's own mappings go first so the configurations in this assembly can adjust them.
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(LabnoteDbContext).Assembly);
    }
}
