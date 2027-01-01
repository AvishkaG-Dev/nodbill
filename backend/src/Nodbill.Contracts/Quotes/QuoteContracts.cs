namespace Nodbill.Contracts.Quotes;

public record SaveQuoteDraftRequest(decimal Hours, int AddedWorkingDays, string? Included, string? NotIncluded);
public record SendQuoteRequest(Guid Revision, decimal HourlyRate, string? Currency);
public record QuoteDraftResponse(decimal? Hours, int AddedWorkingDays, string Included, string NotIncluded, Guid? Revision,
    decimal HourlyRate, string Currency, decimal? Total, int NextVersion, IReadOnlyList<string> Approvers);
public record QuoteResponse(Guid Id, int Version, string Title, string Included, string NotIncluded, decimal Hours, decimal? HourlyRate, string Currency, decimal? Total,
    int AddedWorkingDays, string SentBy, DateTimeOffset SentAt, DecisionResponse? Decision);

public enum DecisionKind { Approved, Declined }
public record DecideQuoteRequest(Guid QuoteId, bool Approve, string? Comment);
public record DecisionResponse(DecisionKind Outcome, int? Number, string Comment, string DecidedBy, DateTimeOffset DecidedAt, DateOnly? DueDateBefore, DateOnly? DueDateAfter);
