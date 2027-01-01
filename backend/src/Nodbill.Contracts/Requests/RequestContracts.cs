namespace Nodbill.Contracts.Requests;

public enum RequestState { Submitted, Estimating, AwaitingDecision, Approved, Declined, InProgress, Done }
/// <summary>Empty for work that is not done, and for people who may not see invoices.</summary>
public enum BillingState { Ready, Invoiced }
public enum RequestOrigin { WhatsApp, Email, Phone, Other }

public record SubmitRequestRequest(Guid ProjectId, string? Title, string? Details, RequestOrigin? Source);
public record RequestResponse(Guid Id, string Title, RequestState Status, Guid ProjectId, string ProjectName, string CustomerName, string CreatedBy, DateTimeOffset CreatedAt,
    decimal? Amount, string? Currency, int? Number, DateTimeOffset? DoneAt, string? DoneBy, BillingState? Billing, string? InvoiceNumber, DateOnly? InvoiceDate);
public record RequestFileResponse(Guid Id, string Name, long Size, bool CustomerCanSee, string AddedBy, DateTimeOffset AddedAt);
public record RequestDetailsResponse(Guid Id, string Title, RequestState Status, Guid ProjectId, string ProjectName, string CustomerName, string CreatedBy, DateTimeOffset CreatedAt,
    decimal? Amount, string? Currency, int? Number, DateTimeOffset? DoneAt, string? DoneBy, BillingState? Billing, string? InvoiceNumber, DateOnly? InvoiceDate,
    string Details, RequestOrigin? Source, IReadOnlyList<RequestFileResponse> Files, bool CanAddFiles);
