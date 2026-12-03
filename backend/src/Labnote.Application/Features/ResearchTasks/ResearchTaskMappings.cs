using Labnote.Application.Features.ResearchTasks.Dtos;
using Labnote.Domain.Entities;

namespace Labnote.Application.Features.ResearchTasks;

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
