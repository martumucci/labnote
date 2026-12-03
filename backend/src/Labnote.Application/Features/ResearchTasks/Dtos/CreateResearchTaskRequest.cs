using Labnote.Domain.Enums;

namespace Labnote.Application.Features.ResearchTasks.Dtos;

public sealed record CreateResearchTaskRequest(
    string Title,
    string? Description,
    ResearchTaskCategory Category,
    DateOnly? DueDate);
