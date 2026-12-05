using Labnote.Tasks.Domain.Enums;

namespace Labnote.Tasks.Application.Features.ResearchTasks.Dtos;

public sealed record ResearchTaskResponse(
    Guid Id,
    string Title,
    string? Description,
    ResearchTaskStatus Status,
    ResearchTaskCategory Category,
    DateOnly? DueDate,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);
