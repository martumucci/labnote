using Labnote.Tasks.Application.Features.ResearchTasks.Dtos;
using Labnote.Tasks.Domain.Entities;

namespace Labnote.Tasks.Application.Features.ResearchTasks;

internal static class ResearchTaskMappings
{
    public static ResearchTaskResponse ToResponse(this ResearchTask task) =>
        new(
            task.Id,
            task.Title,
            task.Description,
            task.Status,
            task.Category,
            task.DueDate,
            task.CreatedAt,
            task.UpdatedAt);
}
