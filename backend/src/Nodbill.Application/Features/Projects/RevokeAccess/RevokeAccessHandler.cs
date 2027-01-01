using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;

namespace Nodbill.Application.Features.Projects.RevokeAccess;

public class RevokeAccessHandler(ProjectAuthorizer access, INodbillDb db)
{
    public async Task<Result<Done>> HandleAsync(Guid projectId, Guid membershipId, CancellationToken ct)
    {
        var project = await access.ManagedProjectAsync(projectId, ct);
        if (project.Error is { } error) return error;
        if (membershipId == access.Me.Id) return Error.Invalid("You cannot remove yourself. Ask an owner or admin.");
        return await db.InTransactionAsync<Done>(async () =>
        {
            await db.LockOrganizationAsync(access.OrganizationId, ct);
            var row = await db.ProjectAccess.SingleOrDefaultAsync(a => a.OrganizationId == access.OrganizationId && a.ProjectId == projectId && a.MembershipId == membershipId, ct);
            if (row is null) return new Done();
            db.ProjectAccess.Remove(row);
            access.Record("project.person_removed", membershipId, projectId);
            return new Done();
        }, ct);
    }
}
