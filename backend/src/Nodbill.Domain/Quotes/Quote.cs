using Nodbill.Domain.Requests;
using Nodbill.Domain.Users;

namespace Nodbill.Domain.Quotes;

/// <summary>One sent version. It is only ever added: PostgreSQL refuses changes, so what the customer saw stays true.</summary>
public class Quote
{
    public Guid Id { get; init; }
    public Guid OrganizationId { get; init; }
    public Guid RequestId { get; init; }
    public ChangeRequest Request { get; init; } = null!;
    /// <summary>1, 2, 3 within a request. Only the highest can be decided on.</summary>
    public int Version { get; init; }
    public required string Title { get; init; }
    public required string Included { get; init; }
    public string NotIncluded { get; init; } = "";
    public decimal Hours { get; init; }
    public decimal HourlyRate { get; init; }
    public required string Currency { get; init; }
    public decimal Total { get; init; }
    public int AddedWorkingDays { get; init; }
    public Guid SentByUserId { get; init; }
    public User SentBy { get; init; } = null!;
    public DateTimeOffset SentAt { get; init; }
    public QuoteDecision? Decision { get; init; }

    public static decimal TotalOf(decimal hours, decimal hourlyRate) => decimal.Round(hours * hourlyRate, 2, MidpointRounding.AwayFromZero);
}

/// <summary>What a manager is still writing. One for each request, and never shown to the customer.</summary>
public class QuoteDraft
{
    public Guid RequestId { get; set; }
    public Guid OrganizationId { get; set; }
    public ChangeRequest Request { get; set; } = null!;
    public decimal Hours { get; set; }
    public int AddedWorkingDays { get; set; }
    public required string Included { get; set; }
    public string NotIncluded { get; set; } = "";
    /// <summary>A new value on every save, so Send can tell whether the preview is still right.</summary>
    public Guid Revision { get; set; }
}
