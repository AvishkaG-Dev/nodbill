using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Persistence;

namespace Nodbill.Application.Authorization;

/// <summary>Opens an organization for the current person. Reads the membership every time, so removal works at once.</summary>
public class OrganizationAuthorizer(INodbillDb db, UserContext user)
{
    public async Task<bool> OpenAsync(Guid organizationId, CancellationToken ct)
    {
        user.UseOrganization(organizationId);
        var membership = await db.Memberships.AsNoTracking()
            .Include(m => m.Organization)
            .Include(m => m.Customer)
            .SingleOrDefaultAsync(m => m.OrganizationId == organizationId && m.UserId == user.UserId && m.RemovedAt == null, ct);
        if (membership is null) return false;
        user.SetMembership(membership);
        return true;
    }
}
