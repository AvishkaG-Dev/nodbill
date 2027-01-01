using Microsoft.AspNetCore.Mvc;
using Nodbill.Api.ErrorHandling;
using Nodbill.Application.Features.Requests;

namespace Nodbill.Api.Controllers;

/// <summary>The steps of approved extra work.</summary>
[Route("api/v1/orgs/{orgId:guid}/requests/{requestId:guid}")]
[Tags("Work")]
public sealed class WorkController(IWorkService work) : NodbillController
{
    [HttpPost("start")]
    [EndpointSummary("Start approved work")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Start(Guid requestId, CancellationToken ct)
    {
        var result = await work.StartAsync(requestId, ct);
        return result.ToNoContent();
    }

    [HttpPost("complete")]
    [EndpointSummary("Mark work as done. It is then ready to invoice")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Complete(Guid requestId, CancellationToken ct)
    {
        var result = await work.CompleteAsync(requestId, ct);
        return result.ToNoContent();
    }

    [HttpPost("reopen")]
    [EndpointSummary("Undo done. Managers only, and not after it was invoiced")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Reopen(Guid requestId, CancellationToken ct)
    {
        var result = await work.ReopenAsync(requestId, ct);
        return result.ToNoContent();
    }
}
