using Microsoft.AspNetCore.Mvc;
using Nodbill.Api.ErrorHandling;
using Nodbill.Application.Features.Projects;
using Nodbill.Contracts.Projects;

namespace Nodbill.Api.Controllers;

/// <summary>Who may open one project.</summary>
[Route("api/v1/orgs/{orgId:guid}/projects/{projectId:guid}")]
[Tags("Project people")]
public sealed class ProjectPeopleController(IProjectPeopleService people) : NodbillController
{
    [HttpGet("people")]
    [EndpointSummary("People on the project")]
    [ProducesResponseType<ProjectPeopleResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectPeopleResponse>> List(Guid projectId, CancellationToken ct)
    {
        var result = await people.ListAsync(projectId, ct);
        return result.ToOk(r => r.ToContract());
    }

    [HttpGet("candidates")]
    [EndpointSummary("People who could be added")]
    [ProducesResponseType<List<CandidateResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<CandidateResponse>>> Candidates(Guid projectId, CancellationToken ct)
    {
        var result = await people.ListCandidatesAsync(projectId, ct);
        return result.ToOk(r => r.ToContract());
    }

    [HttpPost("people")]
    [EndpointSummary("Add people to the project. Safe to repeat")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Add(Guid projectId, GrantAccessRequest body, CancellationToken ct)
    {
        var result = await people.AddAsync(body.ToCommand(projectId), ct);
        return result.ToNoContent();
    }

    [HttpDelete("people/{membershipId:guid}")]
    [EndpointSummary("Remove a person from the project. Safe to repeat")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Remove(Guid projectId, Guid membershipId, CancellationToken ct)
    {
        var result = await people.RemoveAsync(projectId, membershipId, ct);
        return result.ToNoContent();
    }
}
