using Labnote.Domain.Enums;

namespace Labnote.Application.Features.ResearchTasks.Dtos;

public sealed record UpdateResearchTaskRequest(
    string Title,
    string? Description,
    ResearchTaskStatus Status,
    ResearchTaskCategory Category,
    DateOnly? DueDate);
