using Labnote.Tasks.Application.Abstractions;
using Labnote.SharedKernel.Exceptions;
using Labnote.Tasks.Application.Features.ResearchTasks;
using Labnote.Tasks.Application.Features.ResearchTasks.Dtos;
using Labnote.Tasks.Application.Features.ResearchTasks.Validators;
using Labnote.Tasks.Domain.Entities;
using Labnote.Tasks.Domain.Enums;
using Moq;

namespace Labnote.Tasks.Application.UnitTests.Features.ResearchTasks;

// The service runs with its real validators, so validation is exercised the way callers observe it.
public class ResearchTaskServiceTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();

    private readonly Mock<IResearchTaskRepository> _repository = new();
    private readonly ResearchTaskService _service;

    public ResearchTaskServiceTests()
    {
        _service = new ResearchTaskService(
            _repository.Object,
            new CreateResearchTaskRequestValidator(),
            new UpdateResearchTaskRequestValidator());
    }

    private static CreateResearchTaskRequest ValidCreateRequest() =>
        new("Run assay", "Three replicates.", ResearchTaskCategory.Experiment, new DateOnly(2027, 3, 15));

    private static UpdateResearchTaskRequest ValidUpdateRequest() =>
        new(
            "Analyse results",
            "Compare against the control group.",
            ResearchTaskStatus.InProgress,
            ResearchTaskCategory.Analysis,
            new DateOnly(2027, 6, 1));

    /// <summary>
    /// Stores a task the way the repository would return it: only to its owner.
    /// </summary>
    private ResearchTask GivenTaskOwnedBy(Guid ownerId)
    {
        var task = ResearchTask.Create(
            Guid.NewGuid(), ownerId, "Run assay", "Three replicates.", ResearchTaskCategory.Experiment, dueDate: null);

        _repository
            .Setup(repository => repository.GetByIdAsync(task.Id, ownerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(task);

        return task;
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_PersistsPendingTaskOwnedByUserAndReturnsIt()
    {
        var request = new CreateResearchTaskRequest(
            "  Run assay  ", "Three replicates.", ResearchTaskCategory.Experiment, new DateOnly(2027, 3, 15));
        ResearchTask? saved = null;
        _repository
            .Setup(repository => repository.AddAsync(It.IsAny<ResearchTask>(), It.IsAny<CancellationToken>()))
            .Callback((ResearchTask task, CancellationToken _) => saved = task);

        var response = await _service.CreateAsync(OwnerId, request);

        Assert.NotNull(saved);
        Assert.Equal(OwnerId, saved.UserId);
        Assert.NotEqual(Guid.Empty, saved.Id);
        Assert.Equal(saved.Id, response.Id);
        Assert.Equal("Run assay", response.Title);
        Assert.Equal("Three replicates.", response.Description);
        Assert.Equal(ResearchTaskStatus.Pending, response.Status);
        Assert.Equal(ResearchTaskCategory.Experiment, response.Category);
        Assert.Equal(new DateOnly(2027, 3, 15), response.DueDate);
        Assert.Null(response.UpdatedAt);
    }

    [Fact]
    public async Task CreateAsync_TitleAndDescriptionAtMaxLengthAfterTrimming_AreAccepted()
    {
        var request = ValidCreateRequest() with
        {
            Title = $"  {new string('t', ResearchTask.TitleMaxLength)}  ",
            Description = $"  {new string('d', ResearchTask.DescriptionMaxLength)}  ",
        };

        var response = await _service.CreateAsync(OwnerId, request);

        Assert.Equal(ResearchTask.TitleMaxLength, response.Title.Length);
        Assert.Equal(ResearchTask.DescriptionMaxLength, response.Description!.Length);
    }

    public static TheoryData<string?, string?, int, string> InvalidCreateRequests => new()
    {
        { null, "Valid description", (int)ResearchTaskCategory.Experiment, nameof(CreateResearchTaskRequest.Title) },
        { "", "Valid description", (int)ResearchTaskCategory.Experiment, nameof(CreateResearchTaskRequest.Title) },
        { "   ", "Valid description", (int)ResearchTaskCategory.Experiment, nameof(CreateResearchTaskRequest.Title) },
        {
            new string('t', ResearchTask.TitleMaxLength + 1), "Valid description",
            (int)ResearchTaskCategory.Experiment, nameof(CreateResearchTaskRequest.Title)
        },
        {
            "Valid title", new string('d', ResearchTask.DescriptionMaxLength + 1),
            (int)ResearchTaskCategory.Experiment, nameof(CreateResearchTaskRequest.Description)
        },
        { "Valid title", "Valid description", 0, nameof(CreateResearchTaskRequest.Category) },
        { "Valid title", "Valid description", 99, nameof(CreateResearchTaskRequest.Category) },
    };

    [Theory]
    [MemberData(nameof(InvalidCreateRequests))]
    public async Task CreateAsync_InvalidRequest_ThrowsValidationExceptionForFieldAndDoesNotPersist(
        string? title,
        string? description,
        int category,
        string invalidField)
    {
        var request = new CreateResearchTaskRequest(title!, description, (ResearchTaskCategory)category, DueDate: null);

        var exception = await Assert.ThrowsAsync<RequestValidationException>(
            () => _service.CreateAsync(OwnerId, request));

        Assert.Equal([invalidField], exception.Errors.Keys);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateAsync_SeveralInvalidFields_ReportsEachField()
    {
        var request = new CreateResearchTaskRequest("", null, (ResearchTaskCategory)0, DueDate: null);

        var exception = await Assert.ThrowsAsync<RequestValidationException>(
            () => _service.CreateAsync(OwnerId, request));

        Assert.Equal(
            [nameof(CreateResearchTaskRequest.Category), nameof(CreateResearchTaskRequest.Title)],
            exception.Errors.Keys.Order());
    }

    [Fact]
    public async Task GetAllAsync_UserWithTasks_ReturnsThatUsersTasksInRepositoryOrder()
    {
        var newest = ResearchTask.Create(
            Guid.NewGuid(), OwnerId, "Newest", null, ResearchTaskCategory.Analysis, dueDate: null);
        var oldest = ResearchTask.Create(
            Guid.NewGuid(), OwnerId, "Oldest", null, ResearchTaskCategory.Other, dueDate: null);
        _repository
            .Setup(repository => repository.GetByUserIdAsync(OwnerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([newest, oldest]);

        var responses = await _service.GetAllAsync(OwnerId);

        Assert.Equal([newest.Id, oldest.Id], responses.Select(response => response.Id));
        _repository.Verify(
            repository => repository.GetByUserIdAsync(It.Is<Guid>(userId => userId != OwnerId), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetByIdAsync_TaskOwnedByUser_ReturnsTask()
    {
        var task = GivenTaskOwnedBy(OwnerId);

        var response = await _service.GetByIdAsync(OwnerId, task.Id);

        Assert.Equal(task.Id, response.Id);
        Assert.Equal(task.Title, response.Title);
    }

    [Fact]
    public async Task GetByIdAsync_TaskOwnedByAnotherUser_ThrowsNotFoundException()
    {
        var task = GivenTaskOwnedBy(OwnerId);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetByIdAsync(OtherUserId, task.Id));
    }

    [Fact]
    public async Task GetByIdAsync_MissingTask_ThrowsNotFoundException()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetByIdAsync(OwnerId, Guid.NewGuid()));
    }

    [Fact]
    public async Task UpdateAsync_TaskOwnedByUser_UpdatesDetailsAndStatusAndPersists()
    {
        var task = GivenTaskOwnedBy(OwnerId);
        var request = ValidUpdateRequest();

        var response = await _service.UpdateAsync(OwnerId, task.Id, request);

        Assert.Equal(task.Id, response.Id);
        Assert.Equal(request.Title, response.Title);
        Assert.Equal(request.Description, response.Description);
        Assert.Equal(request.Status, response.Status);
        Assert.Equal(request.Category, response.Category);
        Assert.Equal(request.DueDate, response.DueDate);
        Assert.NotNull(response.UpdatedAt);
        Assert.Equal(OwnerId, task.UserId);
        _repository.Verify(repository => repository.UpdateAsync(task, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_TaskOwnedByAnotherUser_ThrowsNotFoundExceptionAndLeavesTaskUntouched()
    {
        var task = GivenTaskOwnedBy(OwnerId);

        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.UpdateAsync(OtherUserId, task.Id, ValidUpdateRequest()));

        Assert.Equal("Run assay", task.Title);
        Assert.Equal(ResearchTaskStatus.Pending, task.Status);
        _repository.Verify(
            repository => repository.UpdateAsync(It.IsAny<ResearchTask>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    public static TheoryData<string?, string?, int, int, string> InvalidUpdateRequests => new()
    {
        {
            "   ", null, (int)ResearchTaskStatus.Completed, (int)ResearchTaskCategory.Analysis,
            nameof(UpdateResearchTaskRequest.Title)
        },
        {
            new string('t', ResearchTask.TitleMaxLength + 1), null, (int)ResearchTaskStatus.Completed,
            (int)ResearchTaskCategory.Analysis, nameof(UpdateResearchTaskRequest.Title)
        },
        {
            "Valid title", new string('d', ResearchTask.DescriptionMaxLength + 1), (int)ResearchTaskStatus.Completed,
            (int)ResearchTaskCategory.Analysis, nameof(UpdateResearchTaskRequest.Description)
        },
        { "Valid title", null, 0, (int)ResearchTaskCategory.Analysis, nameof(UpdateResearchTaskRequest.Status) },
        { "Valid title", null, 4, (int)ResearchTaskCategory.Analysis, nameof(UpdateResearchTaskRequest.Status) },
        { "Valid title", null, (int)ResearchTaskStatus.Completed, 0, nameof(UpdateResearchTaskRequest.Category) },
    };

    [Theory]
    [MemberData(nameof(InvalidUpdateRequests))]
    public async Task UpdateAsync_InvalidRequest_ThrowsValidationExceptionForFieldAndDoesNotPersist(
        string? title,
        string? description,
        int status,
        int category,
        string invalidField)
    {
        var task = GivenTaskOwnedBy(OwnerId);
        var request = new UpdateResearchTaskRequest(
            title!, description, (ResearchTaskStatus)status, (ResearchTaskCategory)category, DueDate: null);

        var exception = await Assert.ThrowsAsync<RequestValidationException>(
            () => _service.UpdateAsync(OwnerId, task.Id, request));

        Assert.Equal([invalidField], exception.Errors.Keys);
        _repository.Verify(
            repository => repository.UpdateAsync(It.IsAny<ResearchTask>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_TaskOwnedByUser_DeletesTask()
    {
        var task = GivenTaskOwnedBy(OwnerId);

        await _service.DeleteAsync(OwnerId, task.Id);

        _repository.Verify(repository => repository.DeleteAsync(task, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_TaskOwnedByAnotherUser_ThrowsNotFoundExceptionAndDoesNotDelete()
    {
        var task = GivenTaskOwnedBy(OwnerId);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(OtherUserId, task.Id));

        _repository.Verify(
            repository => repository.DeleteAsync(It.IsAny<ResearchTask>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
