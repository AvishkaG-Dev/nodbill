using Microsoft.AspNetCore.Mvc;
using Nodbill.Api.ErrorHandling;
using Nodbill.Application.Features.Quotes;
using Nodbill.Contracts.Quotes;

namespace Nodbill.Api.Controllers;

/// <summary>The customer's answer to a quote. Only a customer approver can give it.</summary>
[Route("api/v1/orgs/{orgId:guid}/requests/{requestId:guid}")]
[Tags("Quotes")]
public sealed class QuoteDecisionsController(IQuoteDecisionService decisions) : NodbillController
{
    [HttpPost("decision")]
    [EndpointSummary("Approve or decline the newest version. Asking the same twice returns the first decision")]
    [ProducesResponseType<DecisionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DecisionResponse>> Decide(Guid requestId, DecideQuoteRequest body, CancellationToken ct)
    {
        var result = await decisions.DecideAsync(body.ToCommand(requestId), ct);
        return result.ToOk(d => d.ToContract());
    }

    [HttpGet("receipt")]
    [EndpointSummary("The PDF receipt of an approval")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, "application/pdf")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Receipt(Guid requestId, CancellationToken ct)
    {
        var result = await decisions.GetReceiptAsync(requestId, ct);
        if (result.Error is { } error) return error.ToProblem();
        return File(result.Value!.Content, "application/pdf", result.Value.Name);
    }
}
