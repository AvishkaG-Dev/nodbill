using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Organizations;

internal static class PersonLookup
{
    /// <summary>
    /// Finds someone the caller may change, after locking the agency. Reads the caller again inside the lock,
    /// so two owners removing each other at the same moment cannot both succeed.
    /// </summary>
    public static async Task<Result<Membership>> FindToChangeAsync(INodbillDb db, ProjectAuthorizer access, Guid membershipId, CancellationToken ct)
    {
        await db.LockOrganizationAsync(access.OrganizationId, ct);
        var me = await db.Memberships.AsNoTracking().SingleOrDefaultAsync(m => m.Id == access.Me.Id && m.RemovedAt == null, ct);
        if (me is null || !me.Role.SeesAllProjects()) return Error.NotAllowed;
        var person = await db.Memberships.SingleOrDefaultAsync(m => m.OrganizationId == access.OrganizationId && m.Id == membershipId && m.RemovedAt == null, ct);
        if (person is null) return Error.NotAvailable;
        return me.CanChange(person.Id, person.Role) ? person : Error.NotAllowed;
    }
}
