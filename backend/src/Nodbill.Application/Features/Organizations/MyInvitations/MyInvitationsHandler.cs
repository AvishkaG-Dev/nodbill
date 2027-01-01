using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Organizations.MyInvitations;

public record MyInvitation(Guid Id, string OrganizationName, string InvitedBy, Role Role, string? CustomerName, DateTimeOffset ExpiresAt);

/// <summary>Open invitations sent to the email the person signed in with. Seeing one gives no access: they still have to accept it.</summary>
public class MyInvitationsHandler(UserDirectory users, INodbillDb db, AccessScope scope, TimeProvider clock)
{
    public async Task<List<MyInvitation>> HandleAsync(CancellationToken ct)
    {
        var user = await users.ResolveAsync(ct);
        if (scope.Email is not { } email) return [];
        var now = clock.GetUtcNow();
        var found = await db.Invitations.Where(i => i.Email == email && i.AcceptedAt == null && i.RevokedAt == null && i.ExpiresAt > now)
            .OrderBy(i => i.CreatedAt).Select(i => new { i.Id, i.OrganizationId }).ToListAsync(ct);

        // Names are readable only inside each organization, so open them one at a time.
        var invitations = new List<MyInvitation>();
        foreach (var item in found)
        {
            scope.OrganizationId = item.OrganizationId;
            if (await db.Memberships.AnyAsync(m => m.OrganizationId == item.OrganizationId && m.UserId == user.Id && m.RemovedAt == null, ct)) continue;
            invitations.AddRange(await db.Invitations.Where(i => i.Id == item.Id)
                .Select(i => new MyInvitation(i.Id, i.Organization.Name, i.InvitedBy.DisplayName, i.Role, i.Customer == null ? null : i.Customer.Name, i.ExpiresAt)).ToListAsync(ct));
        }
        scope.OrganizationId = null;
        return invitations;
    }
}
