using Labnote.Tasks.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Labnote.Tasks.Infrastructure.Persistence;

public sealed class TasksDbContext(DbContextOptions<TasksDbContext> options) : DbContext(options)
{
    // The Auth API keeps its tables in the same database, so each context records its migrations in its own table.
    public const string MigrationsHistoryTable = "__EFMigrationsHistory_Tasks";

    public DbSet<ResearchTask> ResearchTasks => Set<ResearchTask>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TasksDbContext).Assembly);
}
