namespace Nodbill.Application.Features.Quotes;

public record SaveDraftCommand(Guid RequestId, decimal Hours, int AddedWorkingDays, string? Included, string? NotIncluded);
/// <summary>The values the sender saw in the preview.</summary>
public record SendQuoteCommand(Guid RequestId, Guid Revision, decimal HourlyRate, string? Currency);
/// <param name="Revision">Empty until the draft is saved. The values then come from the last version, if there is one.</param>
public record QuoteDraftResult(decimal? Hours, int AddedWorkingDays, string Included, string NotIncluded, Guid? Revision,
    decimal HourlyRate, string Currency, decimal? Total, int NextVersion, List<string> Approvers);
/// <summary>The rate and total are empty for people who may not see prices.</summary>
public record QuoteResult(Guid Id, int Version, string Title, string Included, string NotIncluded, decimal Hours, decimal? HourlyRate, string Currency, decimal? Total,
    int AddedWorkingDays, string SentBy, DateTimeOffset SentAt);
