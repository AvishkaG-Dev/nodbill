using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Organizations.RemovePerson;

public class RemovePersonHandler(ProjectAuthorizer access, INodbillDb db, TimeProvider clock)
{
    public async Task<Result<Done>> HandleAsync(Guid membershipId, CancellationToken ct)
    {
        if (!access.Me.Role.SeesAllProjects()) return Error.NotAllowed;
        return await db.InTransactionAsync<Done>(async () =>
        {
            var found = await PersonLookup.FindToChangeAsync(db, access, membershipId, ct);
            if (found.Error is { } error) return error;
            found.Value!.RemovedAt = clock.GetUtcNow();
            // Coming back later must not bring old project access with it.
            db.ProjectAccess.RemoveRange(await db.ProjectAccess.Where(a => a.OrganizationId == access.OrganizationId && a.MembershipId == membershipId).ToListAsync(ct));
            access.Record("person.removed", membershipId);
            return new Done();
        }, ct);
    }
}
