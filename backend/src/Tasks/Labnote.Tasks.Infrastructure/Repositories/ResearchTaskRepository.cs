using Labnote.Tasks.Application.Abstractions;
using Labnote.Tasks.Domain.Entities;
using Labnote.Tasks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Labnote.Tasks.Infrastructure.Repositories;

public sealed class ResearchTaskRepository(TasksDbContext dbContext) : IResearchTaskRepository
{
    public Task<ResearchTask?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.ResearchTasks
            .FirstOrDefaultAsync(task => task.Id == id && task.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<ResearchTask>> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        await dbContext.ResearchTasks
            .AsNoTracking()
            .Where(task => task.UserId == userId)
            .OrderByDescending(task => task.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(ResearchTask task, CancellationToken cancellationToken = default)
    {
        dbContext.ResearchTasks.Add(task);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(ResearchTask task, CancellationToken cancellationToken = default)
    {
        dbContext.ResearchTasks.Update(task);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(ResearchTask task, CancellationToken cancellationToken = default)
    {
        dbContext.ResearchTasks.Remove(task);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
