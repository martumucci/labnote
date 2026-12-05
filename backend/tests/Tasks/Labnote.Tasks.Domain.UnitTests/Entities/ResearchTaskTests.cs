using Labnote.Tasks.Domain.Entities;
using Labnote.Tasks.Domain.Enums;
using Labnote.SharedKernel.Exceptions;

namespace Labnote.Tasks.Domain.UnitTests.Entities;

public class ResearchTaskTests
{
    private static readonly Guid TaskId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateOnly DueDate = new(2027, 3, 15);

    private static ResearchTask CreateTask() =>
        ResearchTask.Create(
            TaskId,
            UserId,
            "Review related work",
            "Collect papers on protein folding.",
            ResearchTaskCategory.LiteratureReview,
            DueDate);

    [Fact]
    public void Create_ValidInput_ReturnsPendingTaskOwnedByUser()
    {
        var before = DateTimeOffset.UtcNow;

        var task = CreateTask();

        var after = DateTimeOffset.UtcNow;
        Assert.Equal(TaskId, task.Id);
        Assert.Equal(UserId, task.UserId);
        Assert.Equal("Review related work", task.Title);
        Assert.Equal("Collect papers on protein folding.", task.Description);
        Assert.Equal(ResearchTaskCategory.LiteratureReview, task.Category);
        Assert.Equal(DueDate, task.DueDate);
        Assert.Equal(ResearchTaskStatus.Pending, task.Status);
        Assert.InRange(task.CreatedAt, before, after);
        Assert.Null(task.UpdatedAt);
    }

    [Fact]
    public void Create_TitleAndDescriptionWithSurroundingWhitespace_TrimsBoth()
    {
        var task = ResearchTask.Create(
            TaskId, UserId, "  Run assay  ", "\tThree replicates.\n", ResearchTaskCategory.Experiment, dueDate: null);

        Assert.Equal("Run assay", task.Title);
        Assert.Equal("Three replicates.", task.Description);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankDescription_StoresNoDescription(string? description)
    {
        var task = ResearchTask.Create(
            TaskId, UserId, "Run assay", description, ResearchTaskCategory.Experiment, dueDate: null);

        Assert.Null(task.Description);
    }

    [Fact]
    public void Create_EmptyTaskId_ThrowsDomainException()
    {
        var act = () => ResearchTask.Create(
            Guid.Empty, UserId, "Run assay", null, ResearchTaskCategory.Experiment, dueDate: null);

        Assert.Throws<DomainException>(act);
    }

    [Fact]
    public void Create_EmptyUserId_ThrowsDomainException()
    {
        var act = () => ResearchTask.Create(
            TaskId, Guid.Empty, "Run assay", null, ResearchTaskCategory.Experiment, dueDate: null);

        Assert.Throws<DomainException>(act);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankTitle_ThrowsDomainException(string? title)
    {
        var act = () => ResearchTask.Create(
            TaskId, UserId, title!, null, ResearchTaskCategory.Experiment, dueDate: null);

        Assert.Throws<DomainException>(act);
    }

    [Fact]
    public void Create_TitleAndDescriptionAtMaxLength_AreAccepted()
    {
        var title = new string('t', ResearchTask.TitleMaxLength);
        var description = new string('d', ResearchTask.DescriptionMaxLength);

        // The limits apply to the trimmed values, so surrounding whitespace does not count.
        var task = ResearchTask.Create(
            TaskId, UserId, $" {title} ", $" {description} ", ResearchTaskCategory.Experiment, dueDate: null);

        Assert.Equal(title, task.Title);
        Assert.Equal(description, task.Description);
    }

    [Fact]
    public void Create_TitleLongerThanMaxLength_ThrowsDomainException()
    {
        var title = new string('t', ResearchTask.TitleMaxLength + 1);

        var act = () => ResearchTask.Create(
            TaskId, UserId, title, null, ResearchTaskCategory.Experiment, dueDate: null);

        Assert.Throws<DomainException>(act);
    }

    [Fact]
    public void Create_DescriptionLongerThanMaxLength_ThrowsDomainException()
    {
        var description = new string('d', ResearchTask.DescriptionMaxLength + 1);

        var act = () => ResearchTask.Create(
            TaskId, UserId, "Run assay", description, ResearchTaskCategory.Experiment, dueDate: null);

        Assert.Throws<DomainException>(act);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(-1)]
    public void Create_UndefinedCategory_ThrowsDomainException(int category)
    {
        var act = () => ResearchTask.Create(
            TaskId, UserId, "Run assay", null, (ResearchTaskCategory)category, dueDate: null);

        Assert.Throws<DomainException>(act);
    }

    [Fact]
    public void UpdateDetails_ValidInput_ReplacesDetailsAndKeepsIdentityOwnerAndStatus()
    {
        var task = CreateTask();
        var createdAt = task.CreatedAt;
        var newDueDate = new DateOnly(2027, 6, 1);

        task.UpdateDetails("  Analyse results  ", "  ", ResearchTaskCategory.Analysis, newDueDate);

        Assert.Equal("Analyse results", task.Title);
        Assert.Null(task.Description);
        Assert.Equal(ResearchTaskCategory.Analysis, task.Category);
        Assert.Equal(newDueDate, task.DueDate);
        Assert.NotNull(task.UpdatedAt);
        Assert.True(task.UpdatedAt >= createdAt);
        Assert.Equal(TaskId, task.Id);
        Assert.Equal(UserId, task.UserId);
        Assert.Equal(createdAt, task.CreatedAt);
        Assert.Equal(ResearchTaskStatus.Pending, task.Status);
    }

    public static TheoryData<string?, string?, int> InvalidDetails => new()
    {
        { "   ", "Valid description", (int)ResearchTaskCategory.Analysis },
        { new string('t', ResearchTask.TitleMaxLength + 1), "Valid description", (int)ResearchTaskCategory.Analysis },
        { "Valid title", new string('d', ResearchTask.DescriptionMaxLength + 1), (int)ResearchTaskCategory.Analysis },
        { "Valid title", "Valid description", 0 },
    };

    [Theory]
    [MemberData(nameof(InvalidDetails))]
    public void UpdateDetails_InvalidInput_ThrowsDomainExceptionAndLeavesTaskUnchanged(
        string? title,
        string? description,
        int category)
    {
        var task = CreateTask();

        var act = () => task.UpdateDetails(title!, description, (ResearchTaskCategory)category, dueDate: null);

        Assert.Throws<DomainException>(act);
        Assert.Equal("Review related work", task.Title);
        Assert.Equal("Collect papers on protein folding.", task.Description);
        Assert.Equal(ResearchTaskCategory.LiteratureReview, task.Category);
        Assert.Equal(DueDate, task.DueDate);
        Assert.Null(task.UpdatedAt);
    }

    [Theory]
    [InlineData(ResearchTaskStatus.Pending)]
    [InlineData(ResearchTaskStatus.InProgress)]
    [InlineData(ResearchTaskStatus.Completed)]
    public void ChangeStatus_DefinedStatus_SetsStatusAndKeepsOwner(ResearchTaskStatus status)
    {
        var task = CreateTask();

        task.ChangeStatus(status);

        Assert.Equal(status, task.Status);
        Assert.NotNull(task.UpdatedAt);
        Assert.Equal(UserId, task.UserId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void ChangeStatus_UndefinedStatus_ThrowsDomainExceptionAndKeepsStatus(int status)
    {
        var task = CreateTask();

        var act = () => task.ChangeStatus((ResearchTaskStatus)status);

        Assert.Throws<DomainException>(act);
        Assert.Equal(ResearchTaskStatus.Pending, task.Status);
        Assert.Null(task.UpdatedAt);
    }
}
