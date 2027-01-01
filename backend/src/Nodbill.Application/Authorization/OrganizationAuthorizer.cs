using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Persistence;

namespace Nodbill.Application.Authorization;

/// <summary>Opens an agency for the current person. Reads the membership every time, so removal works at once.</summary>
public class OrganizationAuthorizer(UserDirectory users, INodbillDb db, AccessScope scope)
{
    public async Task<bool> OpenAsync(Guid organizationId, CancellationToken ct)
    {
        var user = await users.ResolveAsync(ct);
        scope.OrganizationId = organizationId;
        scope.Membership = await db.Memberships.AsNoTracking().Include(x => x.Organization).Include(x => x.Customer)
            .SingleOrDefaultAsync(x => x.OrganizationId == organizationId && x.UserId == user.Id && x.RemovedAt == null, ct);
        return scope.Membership is not null;
    }
}
