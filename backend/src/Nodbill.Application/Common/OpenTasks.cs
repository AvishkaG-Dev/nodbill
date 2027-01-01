using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;

namespace Nodbill.Application.Common;

/// <summary>Frees the open tasks of someone who leaves, so that a manager can give them to somebody else. Finished tasks keep the name.</summary>
public class OpenTasks(INodbillDb db)
{
    /// <summary>Without a project, in the whole organization.</summary>
    public async Task ReleaseAsync(Guid membershipId, Guid? projectId, CancellationToken ct)
    {
        foreach (var task in await db.Tasks.Where(t => t.AssigneeId == membershipId && t.Status != TaskState.Done && (projectId == null || t.ProjectId == projectId)).ToListAsync(ct))
            task.AssigneeId = null;
    }

    /// <summary>After a change of level: tasks that the person can no longer do, or no longer open.</summary>
    public async Task ReleaseAfterRoleChangeAsync(Guid membershipId, Role role, CancellationToken ct)
    {
        if (role.SeesAllProjects()) return;
        var worksOn = role.CanDoWork() ? await db.ProjectAccess.Where(a => a.MembershipId == membershipId).Select(a => a.ProjectId).ToListAsync(ct) : [];
        foreach (var task in await db.Tasks.Where(t => t.AssigneeId == membershipId && t.Status != TaskState.Done && !worksOn.Contains(t.ProjectId)).ToListAsync(ct))
            task.AssigneeId = null;
    }
}
