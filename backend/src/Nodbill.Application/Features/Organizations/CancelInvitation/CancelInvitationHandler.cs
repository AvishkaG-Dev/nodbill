using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Organizations.CancelInvitation;

public class CancelInvitationHandler(ProjectAuthorizer access, INodbillDb db, TimeProvider clock)
{
    public async Task<Result<Done>> HandleAsync(Guid invitationId, CancellationToken ct)
    {
        if (!access.Me.Role.SeesAllProjects()) return Error.NotAllowed;
        return await db.InTransactionAsync<Done>(async () =>
        {
            var invitation = await db.LockedInvitations(access.OrganizationId).SingleOrDefaultAsync(i => i.Id == invitationId, ct);
            if (invitation is null) return Error.NotAvailable;
            if (invitation.AcceptedAt is not null) return Error.Conflict("This invitation was already used. Remove the person instead.");
            if (invitation.RevokedAt is not null) return new Done();
            invitation.RevokedAt = clock.GetUtcNow();
            access.Record("invitation.cancelled", invitation.Id);
            return new Done();
        }, ct);
    }
}
