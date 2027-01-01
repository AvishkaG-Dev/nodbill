namespace Nodbill.Domain.Common;

/// <summary>Append-only history. The API's database role cannot change or delete rows.</summary>
public class AuditEvent
{
    public long Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid ActorUserId { get; set; }
    public required string Action { get; set; }
    public Guid SubjectId { get; set; }
    public Guid? ProjectId { get; set; }
    public string? Detail { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
}
