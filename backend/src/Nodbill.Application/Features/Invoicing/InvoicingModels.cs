namespace Nodbill.Application.Features.Invoicing;

public record RecordInvoiceCommand(Guid RequestId, string? Number, DateOnly Date);

/// <summary>The same work can be in more than one amount, so they are never added together.</summary>
public record BillingTotals(string Currency, decimal Approved, decimal Done, decimal Invoiced, decimal ReadyToInvoice, int ReadyCount);
