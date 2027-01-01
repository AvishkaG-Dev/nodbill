using Microsoft.AspNetCore.Mvc;
using Nodbill.Api.ErrorHandling;
using Nodbill.Application.Features.Invitations;
using Nodbill.Application.Features.Users;
using Nodbill.Contracts.Organizations;
using Nodbill.Contracts.Users;

namespace Nodbill.Api.Controllers;

/// <summary>The signed-in person.</summary>
[Route("api/v1/me")]
[Tags("Me")]
public sealed class MeController(IUserService users, IInvitationAcceptanceService invitations) : NodbillController
{
    [HttpGet]
    [EndpointSummary("The signed-in person and their organizations")]
    [ProducesResponseType<MeResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<MeResponse>> Get(CancellationToken ct)
    {
        var result = await users.GetMeAsync(ct);
        return result.ToContract();
    }

    [HttpGet("invitations")]
    [EndpointSummary("Open invitations for the email the person signed in with")]
    [ProducesResponseType<List<MyInvitationResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<MyInvitationResponse>>> GetInvitations(CancellationToken ct)
    {
        var result = await invitations.ListMineAsync(ct);
        return result.ToContract();
    }

    [HttpPost("invitations/{invitationId:guid}/accept")]
    [EndpointSummary("Join an organization. Safe to repeat")]
    [ProducesResponseType<AcceptInvitationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status410Gone)]
    public async Task<ActionResult<AcceptInvitationResponse>> AcceptInvitation(Guid invitationId, CancellationToken ct)
    {
        var result = await invitations.AcceptMineAsync(invitationId, ct);
        return result.ToOk(id => new AcceptInvitationResponse(id));
    }
}
