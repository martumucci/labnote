using Labnote.Tasks.Domain.Entities;

namespace Labnote.Tasks.Application.Abstractions;

/// <summary>
/// Persistence for research tasks. Write methods persist the change before returning.
/// </summary>
public interface IResearchTaskRepository
{
    /// <summary>
    /// Returns the task only if it is owned by <paramref name="userId"/>; otherwise <c>null</c>,
    /// whether the task is missing or belongs to another user.
    /// </summary>
    Task<ResearchTask?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the tasks owned by <paramref name="userId"/>, newest first.
    /// </summary>
    Task<IReadOnlyList<ResearchTask>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task AddAsync(ResearchTask task, CancellationToken cancellationToken = default);

    Task UpdateAsync(ResearchTask task, CancellationToken cancellationToken = default);

    Task DeleteAsync(ResearchTask task, CancellationToken cancellationToken = default);
}
