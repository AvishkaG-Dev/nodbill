namespace Nodbill.Domain.Common;

/// <summary>An email that still has to go out. Saved together with the change it is about, so neither exists without the other.</summary>
public class OutboxMessage
{
    /// <summary>How long to wait after each failure. After the last one it stops.</summary>
    public static readonly IReadOnlyList<TimeSpan> Waits = [TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(30), TimeSpan.FromHours(2), TimeSpan.FromHours(12)];
    /// <summary>Old news is worse than no news, such as when email was not set up for a while.</summary>
    public static readonly TimeSpan TooOld = TimeSpan.FromDays(3);

    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    /// <summary>Who receives it. Their access is checked again just before sending.</summary>
    public Guid UserId { get; set; }
    public Guid RequestId { get; set; }
    public required string Subject { get; set; }
    public required string Body { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset NextTryAt { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public DateTimeOffset? GivenUpAt { get; set; }
}
