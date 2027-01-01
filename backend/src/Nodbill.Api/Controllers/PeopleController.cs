using Microsoft.AspNetCore.Mvc;
using Nodbill.Api.ErrorHandling;
using Nodbill.Application.Features.People;
using Nodbill.Contracts.Organizations;

namespace Nodbill.Api.Controllers;

/// <summary>Everyone in one organization.</summary>
[Route("api/v1/orgs/{orgId:guid}/people")]
[Tags("People")]
public sealed class PeopleController(IPeopleService people) : NodbillController
{
    [HttpGet]
    [EndpointSummary("People in the organization. Owners and admins")]
    [ProducesResponseType<List<PersonResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<PersonResponse>>> List(CancellationToken ct)
    {
        var result = await people.ListAsync(ct);
        return result.ToOk(r => r.ToContract());
    }

    [HttpPatch("{membershipId:guid}")]
    [EndpointSummary("Change a role. Only owners change owners, and nobody changes themselves")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> ChangeRole(Guid membershipId, ChangeRoleRequest body, CancellationToken ct)
    {
        var result = await people.ChangeRoleAsync(membershipId, body.Role.ToDomain(), ct);
        return result.ToNoContent();
    }

    [HttpDelete("{membershipId:guid}")]
    [EndpointSummary("Remove a person. Their access ends at once")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Remove(Guid membershipId, CancellationToken ct)
    {
        var result = await people.RemoveAsync(membershipId, ct);
        return result.ToNoContent();
    }
}
