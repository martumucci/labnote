using System.Net.Mime;
using Labnote.Api.Common.Authentication;
using Labnote.Tasks.Api.RateLimiting;
using Labnote.Tasks.Application.Features.ResearchTasks;
using Labnote.Tasks.Application.Features.ResearchTasks.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Labnote.Tasks.Api.Controllers;

// Every action passes the caller's id from the token to the service, which only ever returns or changes
// that user's tasks. A task owned by someone else is answered exactly like one that does not exist: 404.
[ApiController]
[Route("api/tasks")]
[Authorize]
// One allowance per user for the whole controller: reads and writes count against the same limit.
[EnableRateLimiting(RateLimitPolicies.Tasks)]
[Tags("Research tasks")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized, MediaTypeNames.Application.ProblemJson)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests, MediaTypeNames.Application.ProblemJson)]
public sealed class ResearchTasksController(IResearchTaskService taskService) : ControllerBase
{
    [EndpointSummary("Lists the current user's research tasks, newest first.")]
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ResearchTaskResponse>>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    public async Task<ActionResult<IReadOnlyList<ResearchTaskResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var tasks = await taskService.GetAllAsync(User.GetUserId(), cancellationToken);

        return Ok(tasks);
    }

    [EndpointSummary("Returns one of the current user's research tasks.")]
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ResearchTaskResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<ResearchTaskResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var task = await taskService.GetByIdAsync(User.GetUserId(), id, cancellationToken);

        return Ok(task);
    }

    [EndpointSummary("Creates a research task for the current user. New tasks start as Pending.")]
    [HttpPost]
    [Consumes(MediaTypeNames.Application.Json)]
    [ProducesResponseType<ResearchTaskResponse>(StatusCodes.Status201Created, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<ResearchTaskResponse>> Create(
        CreateResearchTaskRequest request,
        CancellationToken cancellationToken)
    {
        var task = await taskService.CreateAsync(User.GetUserId(), request, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = task.Id }, task);
    }

    [EndpointSummary("Replaces the details and status of one of the current user's research tasks.")]
    [HttpPut("{id:guid}")]
    [Consumes(MediaTypeNames.Application.Json)]
    [ProducesResponseType<ResearchTaskResponse>(StatusCodes.Status200OK, MediaTypeNames.Application.Json)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, MediaTypeNames.Application.ProblemJson)]
    public async Task<ActionResult<ResearchTaskResponse>> Update(
        Guid id,
        UpdateResearchTaskRequest request,
        CancellationToken cancellationToken)
    {
        var task = await taskService.UpdateAsync(User.GetUserId(), id, request, cancellationToken);

        return Ok(task);
    }

    [EndpointSummary("Deletes one of the current user's research tasks.")]
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, MediaTypeNames.Application.ProblemJson)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden, MediaTypeNames.Application.ProblemJson)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await taskService.DeleteAsync(User.GetUserId(), id, cancellationToken);

        return NoContent();
    }
}
