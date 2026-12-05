using Labnote.Tasks.Domain.Enums;
using Labnote.SharedKernel.Exceptions;

namespace Labnote.Tasks.Domain.Entities;

public sealed class ResearchTask
{
    public const int TitleMaxLength = 150;
    public const int DescriptionMaxLength = 2000;

    private ResearchTask(
        Guid id,
        Guid userId,
        string title,
        string? description,
        ResearchTaskStatus status,
        ResearchTaskCategory category,
        DateOnly? dueDate,
        DateTimeOffset createdAt)
    {
        Id = id;
        UserId = userId;
        Title = title;
        Description = description;
        Status = status;
        Category = category;
        DueDate = dueDate;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private init; }

    // Init-only: ownership is fixed at creation and cannot be reassigned, even from inside the entity.
    public Guid UserId { get; private init; }

    public string Title { get; private set; }

    public string? Description { get; private set; }

    public ResearchTaskStatus Status { get; private set; }

    public ResearchTaskCategory Category { get; private set; }

    public DateOnly? DueDate { get; private set; }

    public DateTimeOffset CreatedAt { get; private init; }

    public DateTimeOffset? UpdatedAt { get; private set; }

    public static ResearchTask Create(
        Guid id,
        Guid userId,
        string title,
        string? description,
        ResearchTaskCategory category,
        DateOnly? dueDate)
    {
        if (id == Guid.Empty)
        {
            throw new DomainException("Task id must not be empty.");
        }

        if (userId == Guid.Empty)
        {
            throw new DomainException("User id must not be empty.");
        }

        return new ResearchTask(
            id,
            userId,
            NormalizeTitle(title),
            NormalizeDescription(description),
            ResearchTaskStatus.Pending,
            EnsureDefined(category),
            dueDate,
            DateTimeOffset.UtcNow);
    }

    public void UpdateDetails(
        string title,
        string? description,
        ResearchTaskCategory category,
        DateOnly? dueDate)
    {
        // Validate everything before assigning so a rejected update leaves the task unchanged.
        var newTitle = NormalizeTitle(title);
        var newDescription = NormalizeDescription(description);
        var newCategory = EnsureDefined(category);

        Title = newTitle;
        Description = newDescription;
        Category = newCategory;
        DueDate = dueDate;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void ChangeStatus(ResearchTaskStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            throw new DomainException($"'{status}' is not a valid task status.");
        }

        Status = status;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private static string NormalizeTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("Title is required.");
        }

        var trimmed = title.Trim();

        if (trimmed.Length > TitleMaxLength)
        {
            throw new DomainException($"Title must not exceed {TitleMaxLength} characters.");
        }

        return trimmed;
    }

    private static string? NormalizeDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        var trimmed = description.Trim();

        if (trimmed.Length > DescriptionMaxLength)
        {
            throw new DomainException($"Description must not exceed {DescriptionMaxLength} characters.");
        }

        return trimmed;
    }

    private static ResearchTaskCategory EnsureDefined(ResearchTaskCategory category)
    {
        if (!Enum.IsDefined(category))
        {
            throw new DomainException($"'{category}' is not a valid task category.");
        }

        return category;
    }
}
