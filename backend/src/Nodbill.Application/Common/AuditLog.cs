using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Domain.Common;

namespace Nodbill.Application.Common;

/// <summary>Adds to the history of the open organization. Saved together with the change it describes.</summary>
public class AuditLog(INodbillDb db, UserContext user, TimeProvider clock)
{
    public void Record(string action, Guid subjectId, Guid? projectId = null, string? detail = null) => db.AuditEvents.Add(new AuditEvent
    {
        OrganizationId = user.FilterOrganizationId ?? throw new InvalidOperationException("No organization is open."),
        ActorUserId = user.UserId,
        Action = action,
        SubjectId = subjectId,
        ProjectId = projectId,
        Detail = detail,
        OccurredAt = clock.GetUtcNow(),
    });
}
