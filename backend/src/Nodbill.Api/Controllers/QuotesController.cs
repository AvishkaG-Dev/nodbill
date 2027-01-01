using Microsoft.AspNetCore.Mvc;
using Nodbill.Api.ErrorHandling;
using Nodbill.Application.Features.Quotes;
using Nodbill.Contracts.Common;
using Nodbill.Contracts.Quotes;

namespace Nodbill.Api.Controllers;

/// <summary>The price for a request. A sent version never changes.</summary>
[Route("api/v1/orgs/{orgId:guid}/requests/{requestId:guid}")]
[Tags("Quotes")]
public sealed class QuotesController(IQuoteService quotes) : NodbillController
{
    [HttpGet("quotes")]
    [EndpointSummary("Sent versions, newest first")]
    [ProducesResponseType<List<QuoteResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<QuoteResponse>>> List(Guid requestId, CancellationToken ct)
    {
        var result = await quotes.ListAsync(requestId, ct);
        return result.ToOk(q => q.ToContract());
    }

    [HttpGet("quote-draft")]
    [EndpointSummary("What is being written, with the price of today. Owners, admins and managers")]
    [ProducesResponseType<QuoteDraftResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QuoteDraftResponse>> GetDraft(Guid requestId, CancellationToken ct)
    {
        var result = await quotes.GetDraftAsync(requestId, ct);
        return result.ToOk(d => d.ToContract());
    }

    [HttpPut("quote-draft")]
    [EndpointSummary("Save the draft")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> SaveDraft(Guid requestId, SaveQuoteDraftRequest body, CancellationToken ct)
    {
        var result = await quotes.SaveDraftAsync(body.ToCommand(requestId), ct);
        return result.ToNoContent();
    }

    [HttpPost("quotes")]
    [EndpointSummary("Send the draft as the next version. Refused when it is not what the sender previewed")]
    [ProducesResponseType<CreatedResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CreatedResponse>> Send(Guid requestId, SendQuoteRequest body, CancellationToken ct)
    {
        var result = await quotes.SendAsync(body.ToCommand(requestId), ct);
        return result.ToCreated(id => new CreatedResponse(id));
    }
}
