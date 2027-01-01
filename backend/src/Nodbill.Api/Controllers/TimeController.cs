using Microsoft.AspNetCore.Mvc;
using Nodbill.Api.ErrorHandling;
using Nodbill.Application.Features.Time;
using Nodbill.Contracts.Common;
using Nodbill.Contracts.Time;

namespace Nodbill.Api.Controllers;

/// <summary>Hours that people write down, and what is left of the agreed hours.</summary>
[Route("api/v1/orgs/{orgId:guid}")]
[Tags("Time")]
public sealed class TimeController(ITimeService time) : NodbillController
{
    [HttpGet("projects/{projectId:guid}/time")]
    [EndpointSummary("Agreed, used and left hours, and the working days until the due date")]
    [ProducesResponseType<ProjectTimeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectTimeResponse>> Project(Guid projectId, CancellationToken ct)
    {
        var result = await time.GetProjectAsync(projectId, ct);
        return result.ToOk(t => t.ToContract());
    }

    [HttpGet("time/projects")]
    [EndpointSummary("Hours of every project with agreed hours, the fullest first. Managers only")]
    [ProducesResponseType<List<ProjectHoursResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<ProjectHoursResponse>>> Projects(CancellationToken ct)
    {
        var result = await time.ListProjectsAsync(ct);
        return result.ToOk(p => p.ToContract());
    }

    [HttpGet("time/entries")]
    [EndpointSummary("The newest 200 entries: the person's own, or all of their projects for managers. With mine=true only their own")]
    [ProducesResponseType<List<TimeEntryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<TimeEntryResponse>>> Entries(Guid? projectId, bool mine, CancellationToken ct)
    {
        var result = await time.ListEntriesAsync(projectId, mine, ct);
        return result.ToOk(e => e.ToContract());
    }

    [HttpPost("time/entries")]
    [EndpointSummary("Add your own hours to one task or one piece of extra work")]
    [ProducesResponseType<CreatedResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CreatedResponse>> Add(AddTimeRequest body, CancellationToken ct)
    {
        var result = await time.AddAsync(body.ToCommand(), ct);
        return result.ToCreated(id => new CreatedResponse(id));
    }

    [HttpDelete("time/entries/{entryId:guid}")]
    [EndpointSummary("Remove a wrong entry. It stays in the history")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Remove(Guid entryId, CancellationToken ct)
    {
        var result = await time.RemoveAsync(entryId, ct);
        return result.ToNoContent();
    }
}
