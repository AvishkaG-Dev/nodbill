using Microsoft.AspNetCore.Mvc;
using Nodbill.Api.ErrorHandling;
using Nodbill.Application.Features.Tasks;
using Nodbill.Contracts.Common;
using Nodbill.Contracts.Tasks;

namespace Nodbill.Api.Controllers;

/// <summary>Work that is part of the agreed price of a project.</summary>
[Route("api/v1/orgs/{orgId:guid}")]
[Tags("Tasks")]
public sealed class TasksController(ITaskService tasks) : NodbillController
{
    [HttpGet("tasks")]
    [EndpointSummary("Tasks of the projects the person may open. A customer gets only shared tasks")]
    [ProducesResponseType<List<TaskResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<TaskResponse>>> List(Guid? projectId, CancellationToken ct)
    {
        var result = await tasks.ListAsync(projectId, ct);
        return result.ToContract();
    }

    [HttpPost("projects/{projectId:guid}/tasks")]
    [EndpointSummary("Add a task. Managers only")]
    [ProducesResponseType<CreatedResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CreatedResponse>> Add(Guid projectId, SaveTaskRequest body, CancellationToken ct)
    {
        var result = await tasks.AddAsync(projectId, body.ToCommand(), ct);
        return result.ToCreated(id => new CreatedResponse(id));
    }

    [HttpPut("tasks/{taskId:guid}")]
    [EndpointSummary("Change a task. Managers only")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Change(Guid taskId, SaveTaskRequest body, CancellationToken ct)
    {
        var result = await tasks.ChangeAsync(taskId, body.ToCommand(), ct);
        return result.ToNoContent();
    }

    [HttpPut("tasks/{taskId:guid}/status")]
    [EndpointSummary("Move a task to another step")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Move(Guid taskId, MoveTaskRequest body, CancellationToken ct)
    {
        var result = await tasks.MoveAsync(taskId, body.Status.ToDomain(), ct);
        return result.ToNoContent();
    }

    [HttpDelete("tasks/{taskId:guid}")]
    [EndpointSummary("Remove a task that has no hours. Managers only")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Remove(Guid taskId, CancellationToken ct)
    {
        var result = await tasks.RemoveAsync(taskId, ct);
        return result.ToNoContent();
    }
}
