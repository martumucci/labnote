using System.Reflection;
using System.Security.Claims;
using Labnote.Tasks.Application.Features.ResearchTasks;
using Labnote.Tasks.Application.Features.ResearchTasks.Dtos;
using Labnote.Tasks.Domain.Enums;
using Labnote.Tasks.Api.Controllers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Labnote.Tasks.Api.UnitTests.Controllers;

// The service is set up only for the user id and cancellation token of the current request, so a
// controller that passed anything else would get nothing back and fail the response assertions.
public class ResearchTasksControllerTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly Mock<IResearchTaskService> _taskService = new();
    private readonly CancellationToken _requestAborted = new CancellationTokenSource().Token;

    private ResearchTasksController CreateController(string? subject)
    {
        Claim[] claims = subject is null ? [] : [new Claim("sub", subject)];
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Bearer"));

        return new ResearchTasksController(_taskService.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } },
        };
    }

    private ResearchTasksController CreateControllerForUser() => CreateController(UserId.ToString());

    private static ResearchTaskResponse TaskResponse() =>
        new(
            Guid.NewGuid(),
            "Run assay",
            "Three replicates.",
            ResearchTaskStatus.InProgress,
            ResearchTaskCategory.Experiment,
            new DateOnly(2027, 3, 15),
            new DateTimeOffset(2027, 1, 10, 9, 0, 0, TimeSpan.Zero),
            UpdatedAt: null);

    [Fact]
    public async Task GetAll_AuthenticatedUser_ReturnsOkWithThatUsersTasks()
    {
        IReadOnlyList<ResearchTaskResponse> tasks = [TaskResponse(), TaskResponse()];
        _taskService.Setup(service => service.GetAllAsync(UserId, _requestAborted)).ReturnsAsync(tasks);

        var result = await CreateControllerForUser().GetAll(_requestAborted);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(tasks, ok.Value);
    }

    [Fact]
    public async Task GetById_AuthenticatedUser_ReturnsOkWithTask()
    {
        var task = TaskResponse();
        _taskService.Setup(service => service.GetByIdAsync(UserId, task.Id, _requestAborted)).ReturnsAsync(task);

        var result = await CreateControllerForUser().GetById(task.Id, _requestAborted);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(task, ok.Value);
    }

    [Fact]
    public async Task Create_AuthenticatedUser_ReturnsCreatedWithTaskAndItsLocation()
    {
        var request = new CreateResearchTaskRequest("Run assay", null, ResearchTaskCategory.Experiment, DueDate: null);
        var task = TaskResponse();
        _taskService.Setup(service => service.CreateAsync(UserId, request, _requestAborted)).ReturnsAsync(task);

        var result = await CreateControllerForUser().Create(request, _requestAborted);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
        Assert.Equal(nameof(ResearchTasksController.GetById), created.ActionName);
        Assert.Equal(task.Id, created.RouteValues?["id"]);
        Assert.Same(task, created.Value);
    }

    [Fact]
    public async Task Update_AuthenticatedUser_ReturnsOkWithUpdatedTask()
    {
        var request = new UpdateResearchTaskRequest(
            "Run assay", null, ResearchTaskStatus.Completed, ResearchTaskCategory.Experiment, DueDate: null);
        var task = TaskResponse();
        _taskService
            .Setup(service => service.UpdateAsync(UserId, task.Id, request, _requestAborted))
            .ReturnsAsync(task);

        var result = await CreateControllerForUser().Update(task.Id, request, _requestAborted);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(task, ok.Value);
    }

    [Fact]
    public async Task Delete_AuthenticatedUser_DeletesThatUsersTaskAndReturnsNoContent()
    {
        var taskId = Guid.NewGuid();

        var result = await CreateControllerForUser().Delete(taskId, _requestAborted);

        Assert.IsType<NoContentResult>(result);
        _taskService.Verify(service => service.DeleteAsync(UserId, taskId, _requestAborted), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task AnyAction_TokenSubjectIsNotAUserId_ThrowsWithoutCallingService(string? subject)
    {
        var controller = CreateController(subject);
        var taskId = Guid.NewGuid();
        var createRequest = new CreateResearchTaskRequest("Run assay", null, ResearchTaskCategory.Experiment, DueDate: null);
        var updateRequest = new UpdateResearchTaskRequest(
            "Run assay", null, ResearchTaskStatus.Completed, ResearchTaskCategory.Experiment, DueDate: null);

        await Assert.ThrowsAsync<InvalidOperationException>(() => controller.GetAll(_requestAborted));
        await Assert.ThrowsAsync<InvalidOperationException>(() => controller.GetById(taskId, _requestAborted));
        await Assert.ThrowsAsync<InvalidOperationException>(() => controller.Create(createRequest, _requestAborted));
        await Assert.ThrowsAsync<InvalidOperationException>(() => controller.Update(taskId, updateRequest, _requestAborted));
        await Assert.ThrowsAsync<InvalidOperationException>(() => controller.Delete(taskId, _requestAborted));
        _taskService.VerifyNoOtherCalls();
    }

    [Fact]
    public void Controller_EveryEndpoint_RequiresAuthorization()
    {
        var controller = typeof(ResearchTasksController);

        Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
        Assert.DoesNotContain(controller.GetMethods(), action => action.IsDefined(typeof(AllowAnonymousAttribute)));
    }
}
