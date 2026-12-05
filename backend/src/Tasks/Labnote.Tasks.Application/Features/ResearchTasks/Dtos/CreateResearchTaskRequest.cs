using Labnote.Tasks.Domain.Enums;

namespace Labnote.Tasks.Application.Features.ResearchTasks.Dtos;

public sealed record CreateResearchTaskRequest(
    string Title,
    string? Description,
    ResearchTaskCategory Category,
    DateOnly? DueDate);
