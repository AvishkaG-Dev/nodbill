using Nodbill.Domain.Users;

namespace Nodbill.Domain.Quotes;

public enum DecisionOutcome { Approved, Declined }

/// <summary>What the customer decided about one version. Only ever added: PostgreSQL refuses changes.</summary>
public class QuoteDecision
{
    public const int MaxComment = 2000;

    public Guid Id { get; init; }
    public Guid OrganizationId { get; init; }
    public Guid ProjectId { get; init; }
    public Guid RequestId { get; init; }
    public Guid QuoteId { get; init; }
    public Quote Quote { get; init; } = null!;
    public DecisionOutcome Outcome { get; init; }
    /// <summary>The 2 of CR-02. Counts approvals within a project, so a declined quote has none.</summary>
    public int? Number { get; init; }
    public string Comment { get; init; } = "";
    public Guid DecidedByUserId { get; init; }
    public User DecidedBy { get; init; } = null!;
    public DateTimeOffset DecidedAt { get; init; }
    public DateOnly? DueDateBefore { get; init; }
    public DateOnly? DueDateAfter { get; init; }

    public static string NumberText(int number) => FormattableString.Invariant($"CR-{number:00}");
}
