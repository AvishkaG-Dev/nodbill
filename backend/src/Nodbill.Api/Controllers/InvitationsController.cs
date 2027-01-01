using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Nodbill.Api.ErrorHandling;
using Nodbill.Api.Middleware;
using Nodbill.Application.Features.Invitations;
using Nodbill.Contracts.Organizations;

namespace Nodbill.Api.Controllers;

/// <summary>Invitation links. Outside an organization, because the person does not belong to it yet.</summary>
[Route("api/v1/invitations")]
[Tags("Invitations")]
[EnableRateLimiting(RateLimits.Invitations)]
public sealed class InvitationsController(IInvitationAcceptanceService invitations) : NodbillController
{
    [HttpPost("preview")]
    [AllowAnonymous]
    [EndpointSummary("Who invited the person, and to which organization")]
    [ProducesResponseType<InvitationPreviewResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status410Gone)]
    public async Task<ActionResult<InvitationPreviewResponse>> Preview(InvitationTokenRequest body, CancellationToken ct)
    {
        var result = await invitations.PreviewAsync(body.Token, ct);
        return result.ToOk(p => p.ToContract());
    }

    [HttpPost("accept")]
    [EndpointSummary("Join with the secret from the link. Safe to repeat")]
    [ProducesResponseType<AcceptInvitationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status410Gone)]
    public async Task<ActionResult<AcceptInvitationResponse>> Accept(InvitationTokenRequest body, CancellationToken ct)
    {
        var result = await invitations.AcceptByLinkAsync(body.Token, ct);
        return result.ToOk(id => new AcceptInvitationResponse(id));
    }
}
