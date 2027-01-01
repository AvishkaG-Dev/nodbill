namespace Nodbill.Contracts.Invoicing;

public record RecordInvoiceRequest(string? Number, DateOnly Date);
public record BillingTotalsResponse(string Currency, decimal Approved, decimal Done, decimal Invoiced, decimal ReadyToInvoice, int ReadyCount);
