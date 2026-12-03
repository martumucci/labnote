using Labnote.Domain.Enums;

namespace Labnote.Application.Features.ResearchTasks.Dtos;

public sealed record ResearchTaskResponse(
    Guid Id,
    string Title,
    string? Description,
    ResearchTaskStatus Status,
    ResearchTaskCategory Category,
    DateOnly? DueDate,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);
