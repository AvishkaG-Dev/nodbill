using Microsoft.AspNetCore.Mvc;
using Nodbill.Api.ErrorHandling;
using Nodbill.Application.Features.Invoicing;
using Nodbill.Contracts.Invoicing;

namespace Nodbill.Api.Controllers;

/// <summary>Totals of extra work, and invoices that were made in another program.</summary>
[Route("api/v1/orgs/{orgId:guid}")]
[Tags("Invoicing")]
public sealed class InvoicingController(IInvoicingService invoicing) : NodbillController
{
    [HttpGet("billing/totals")]
    [EndpointSummary("Approved, done, invoiced and ready to invoice, for each currency")]
    [ProducesResponseType<List<BillingTotalsResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<BillingTotalsResponse>>> Totals(Guid? projectId, CancellationToken ct)
    {
        var result = await invoicing.GetTotalsAsync(projectId, ct);
        return result.ToOk(t => t.ToContract());
    }

    [HttpPut("requests/{requestId:guid}/invoice")]
    [EndpointSummary("Record the invoice of finished work")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Record(Guid requestId, RecordInvoiceRequest body, CancellationToken ct)
    {
        var result = await invoicing.RecordAsync(body.ToCommand(requestId), ct);
        return result.ToNoContent();
    }

    [HttpDelete("requests/{requestId:guid}/invoice")]
    [EndpointSummary("Remove a wrong invoice record. The work is ready to invoice again")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Remove(Guid requestId, CancellationToken ct)
    {
        var result = await invoicing.RemoveAsync(requestId, ct);
        return result.ToNoContent();
    }
}
