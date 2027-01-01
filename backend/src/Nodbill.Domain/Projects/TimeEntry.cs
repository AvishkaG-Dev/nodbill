using Nodbill.Domain.Requests;
using Nodbill.Domain.Users;

namespace Nodbill.Domain.Projects;

/// <summary>Hours of one person on one day, for one task or one piece of extra work. Never changed: a wrong one is removed and added again.</summary>
public class TimeEntry
{
    public const int MaxNote = 500;

    public Guid Id { get; init; }
    public Guid OrganizationId { get; init; }
    public Guid ProjectId { get; init; }
    public Project Project { get; init; } = null!;
    /// <summary>Uses the agreed hours of the project.</summary>
    public Guid? TaskId { get; init; }
    public ProjectTask? Task { get; init; }
    /// <summary>Counted separately, because the customer pays for it separately.</summary>
    public Guid? RequestId { get; init; }
    public ChangeRequest? Request { get; init; }
    public Guid UserId { get; init; }
    public User User { get; init; } = null!;
    public decimal Hours { get; init; }
    public DateOnly Date { get; init; }
    public string Note { get; init; } = "";
    public DateTimeOffset AddedAt { get; init; }
    public DateTimeOffset? RemovedAt { get; set; }
    public Guid? RemovedByUserId { get; set; }
}
