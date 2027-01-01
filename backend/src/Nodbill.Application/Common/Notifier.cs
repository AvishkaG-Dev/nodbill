using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Domain.Common;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Common;

/// <summary>Queues emails. Call it inside the transaction of the change, so both are saved or neither is.</summary>
public class Notifier(IUserContext user, INodbillDb db, TimeProvider clock)
{
    public void Queue(IEnumerable<Guid> userIds, Guid requestId, string subject, string body)
    {
        var now = clock.GetUtcNow();
        foreach (var userId in userIds.Distinct())
            db.OutboxMessages.Add(new OutboxMessage
            {
                Id = Guid.CreateVersion7(), OrganizationId = user.CurrentOrganizationId, UserId = userId, RequestId = requestId,
                // A line break in a name must not start a new line in the subject.
                Subject = string.Join(' ', subject.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)), Body = body, CreatedAt = now, NextTryAt = now,
            });
    }

    /// <summary>People with this level on the project.</summary>
    public Task<List<Guid>> OnProjectAsync(Guid projectId, Role role, CancellationToken ct) => db.ProjectAccess
        .Where(a => a.ProjectId == projectId && a.Membership.Role == role && a.Membership.RemovedAt == null)
        .Select(a => a.Membership.UserId).ToListAsync(ct);

    /// <summary>People with this level on the project. Without one, the owners and admins, so nothing is missed.</summary>
    public async Task<List<Guid>> OnProjectOrOwnersAsync(Guid projectId, Role role, CancellationToken ct)
    {
        var people = await OnProjectAsync(projectId, role, ct);
        return people.Count > 0 ? people : await db.Memberships
            .Where(m => m.RemovedAt == null && (m.Role == Role.Owner || m.Role == Role.Admin)).Select(m => m.UserId).ToListAsync(ct);
    }
}
