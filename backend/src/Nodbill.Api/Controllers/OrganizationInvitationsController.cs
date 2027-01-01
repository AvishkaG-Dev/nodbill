using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Nodbill.Api.ErrorHandling;
using Nodbill.Api.Middleware;
using Nodbill.Application.Features.Invitations;
using Nodbill.Contracts.Organizations;

namespace Nodbill.Api.Controllers;

/// <summary>Invitations that one organization sends.</summary>
[Route("api/v1/orgs/{orgId:guid}/invitations")]
[Tags("Invitations")]
public sealed class OrganizationInvitationsController(IInvitationService invitations) : NodbillController
{
    [HttpGet]
    [EndpointSummary("Open invitations. Owners and admins")]
    [ProducesResponseType<List<InvitationResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<InvitationResponse>>> List(CancellationToken ct)
    {
        var result = await invitations.ListAsync(ct);
        return result.ToOk(r => r.ToContract());
    }

    [HttpPost]
    [EnableRateLimiting(RateLimits.Invitations)]
    [EndpointSummary("Invite a person. Replaces an older open invitation to the same email")]
    [ProducesResponseType<InvitationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<InvitationResponse>> Send(SendInvitationRequest body, CancellationToken ct)
    {
        var result = await invitations.SendAsync(body.ToCommand(), ct);
        return result.ToCreated(r => r.ToContract());
    }

    [HttpDelete("{invitationId:guid}")]
    [EndpointSummary("Cancel an invitation")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Cancel(Guid invitationId, CancellationToken ct)
    {
        var result = await invitations.CancelAsync(invitationId, ct);
        return result.ToNoContent();
    }
}
