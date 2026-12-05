using Labnote.SharedKernel.Exceptions;
using Labnote.Tasks.Application.Features.ResearchTasks.Dtos;

namespace Labnote.Tasks.Application.Features.ResearchTasks;

/// <summary>
/// Research task operations, always scoped to the calling user. Tasks are looked up by id and owner together,
/// so a task that belongs to another user is treated as missing: those calls throw <see cref="NotFoundException"/>.
/// </summary>
public interface IResearchTaskService
{
    /// <exception cref="RequestValidationException">The request is invalid.</exception>
    Task<ResearchTaskResponse> CreateAsync(
        Guid userId,
        CreateResearchTaskRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ResearchTaskResponse>> GetAllAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <exception cref="NotFoundException">The task does not exist or belongs to another user.</exception>
    Task<ResearchTaskResponse> GetByIdAsync(Guid userId, Guid taskId, CancellationToken cancellationToken = default);

    /// <exception cref="RequestValidationException">The request is invalid.</exception>
    /// <exception cref="NotFoundException">The task does not exist or belongs to another user.</exception>
    Task<ResearchTaskResponse> UpdateAsync(
        Guid userId,
        Guid taskId,
        UpdateResearchTaskRequest request,
        CancellationToken cancellationToken = default);

    /// <exception cref="NotFoundException">The task does not exist or belongs to another user.</exception>
    Task DeleteAsync(Guid userId, Guid taskId, CancellationToken cancellationToken = default);
}
