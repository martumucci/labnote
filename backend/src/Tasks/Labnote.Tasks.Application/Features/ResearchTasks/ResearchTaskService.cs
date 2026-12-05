using FluentValidation;
using Labnote.Tasks.Application.Abstractions;
using Labnote.SharedKernel.Exceptions;
using Labnote.SharedKernel.Validation;
using Labnote.Tasks.Application.Features.ResearchTasks.Dtos;
using Labnote.Tasks.Domain.Entities;

namespace Labnote.Tasks.Application.Features.ResearchTasks;

public sealed class ResearchTaskService(
    IResearchTaskRepository repository,
    IValidator<CreateResearchTaskRequest> createValidator,
    IValidator<UpdateResearchTaskRequest> updateValidator) : IResearchTaskService
{
    public async Task<ResearchTaskResponse> CreateAsync(
        Guid userId,
        CreateResearchTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        await createValidator.ValidateOrThrowAsync(request, cancellationToken);

        var task = ResearchTask.Create(
            Guid.NewGuid(),
            userId,
            request.Title,
            request.Description,
            request.Category,
            request.DueDate);

        await repository.AddAsync(task, cancellationToken);

        return task.ToResponse();
    }

    public async Task<IReadOnlyList<ResearchTaskResponse>> GetAllAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var tasks = await repository.GetByUserIdAsync(userId, cancellationToken);

        return [.. tasks.Select(task => task.ToResponse())];
    }

    public async Task<ResearchTaskResponse> GetByIdAsync(
        Guid userId,
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        var task = await GetOwnedTaskAsync(userId, taskId, cancellationToken);

        return task.ToResponse();
    }

    public async Task<ResearchTaskResponse> UpdateAsync(
        Guid userId,
        Guid taskId,
        UpdateResearchTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        await updateValidator.ValidateOrThrowAsync(request, cancellationToken);

        var task = await GetOwnedTaskAsync(userId, taskId, cancellationToken);

        task.UpdateDetails(request.Title, request.Description, request.Category, request.DueDate);
        task.ChangeStatus(request.Status);

        await repository.UpdateAsync(task, cancellationToken);

        return task.ToResponse();
    }

    public async Task DeleteAsync(Guid userId, Guid taskId, CancellationToken cancellationToken = default)
    {
        var task = await GetOwnedTaskAsync(userId, taskId, cancellationToken);

        await repository.DeleteAsync(task, cancellationToken);
    }

    private async Task<ResearchTask> GetOwnedTaskAsync(Guid userId, Guid taskId, CancellationToken cancellationToken)
    {
        // The repository filters by owner, so another user's task is indistinguishable from a missing one.
        return await repository.GetByIdAsync(taskId, userId, cancellationToken)
            ?? throw new NotFoundException($"Research task '{taskId}' was not found.");
    }
}
