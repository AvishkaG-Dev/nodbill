using Nodbill.Application.Common;

namespace Nodbill.Application.Features.Invoicing;

/// <summary>What was approved, done and invoiced, and the invoices made in another program.</summary>
public interface IInvoicingService
{
    /// <summary>One line for each currency, of the projects that the person can open.</summary>
    Task<Result<List<BillingTotals>>> GetTotalsAsync(Guid? projectId, CancellationToken ct);
    Task<Result<Done>> RecordAsync(RecordInvoiceCommand command, CancellationToken ct);
    /// <summary>For a wrong record. The work is ready to invoice again.</summary>
    Task<Result<Done>> RemoveAsync(Guid requestId, CancellationToken ct);
}
