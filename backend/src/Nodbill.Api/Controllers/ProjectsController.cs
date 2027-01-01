using Microsoft.AspNetCore.Mvc;
using Nodbill.Api.ErrorHandling;
using Nodbill.Application.Features.Projects;
using Nodbill.Contracts.Common;
using Nodbill.Contracts.Projects;

namespace Nodbill.Api.Controllers;

/// <summary>A project the person may not open looks the same as one that does not exist.</summary>
[Route("api/v1/orgs/{orgId:guid}/projects")]
[Tags("Projects")]
public sealed class ProjectsController(IProjectService projects) : NodbillController
{
    [HttpGet]
    [EndpointSummary("Projects the person may open")]
    [ProducesResponseType<List<ProjectResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<ProjectResponse>>> List(CancellationToken ct)
    {
        var result = await projects.ListAsync(ct);
        return result.ToContract();
    }

    [HttpGet("{projectId:guid}")]
    [EndpointSummary("One project")]
    [ProducesResponseType<ProjectDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectDetailsResponse>> Get(Guid projectId, CancellationToken ct)
    {
        var result = await projects.GetAsync(projectId, ct);
        return result.ToOk(p => p.ToContract());
    }

    [HttpPost]
    [EndpointSummary("Create a project. Owners, admins and managers")]
    [ProducesResponseType<CreatedResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CreatedResponse>> Create(SaveProjectRequest body, CancellationToken ct)
    {
        var result = await projects.CreateAsync(body.ToCommand(), ct);
        return result.ToCreated(id => new CreatedResponse(id));
    }

    [HttpPut("{projectId:guid}")]
    [EndpointSummary("Change a project")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Change(Guid projectId, SaveProjectRequest body, CancellationToken ct)
    {
        var result = await projects.ChangeAsync(projectId, body.ToCommand(), ct);
        return result.ToNoContent();
    }
}
