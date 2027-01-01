using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;

namespace Nodbill.Application.Features.Invitations;

/// <summary>Accepting always needs a sign-in with the invited email, which Entra has checked.</summary>
public class InvitationAcceptanceService(
    UserContext user,
    INodbillDb db,
    AuditLog audit,
    TimeProvider clock) : IInvitationAcceptanceService
{
    public async Task<Result<InvitationPreview>> PreviewAsync(string? token, CancellationToken ct)
    {
        if (!InvitationSecret.TryRead(token, out var organizationId, out var hash)) return Error.InvitationEnded;
        user.UseOrganization(organizationId);
        var now = clock.GetUtcNow();
        var preview = await db.Invitations
            .Where(i => i.OrganizationId == organizationId && i.SecretHash == hash)
            .Where(i => i.AcceptedAt == null && i.RevokedAt == null && i.ExpiresAt > now)
            .Select(i => new InvitationPreview(i.Organization.Name, i.InvitedBy.DisplayName, i.Email, i.Role,
                i.Customer == null ? null : i.Customer.Name, i.ExpiresAt))
            .SingleOrDefaultAsync(ct);
        return preview is null ? Error.InvitationEnded : preview;
    }

    public async Task<List<MyInvitation>> ListMineAsync(CancellationToken ct)
    {
        if (user.SignInEmail is not { } email) return [];
        var now = clock.GetUtcNow();
        var found = await db.Invitations
            .IgnoreQueryFilters() // From any organization, but only to this email.
            .Where(i => i.Email == email && i.AcceptedAt == null && i.RevokedAt == null && i.ExpiresAt > now)
            .OrderBy(i => i.CreatedAt).Select(i => new { i.Id, i.OrganizationId }).ToListAsync(ct);

        // Names are readable only inside each organization, so open them one at a time.
        var invitations = new List<MyInvitation>();
        foreach (var item in found)
        {
            user.UseOrganization(item.OrganizationId);
            if (await db.Memberships.AnyAsync(m => m.OrganizationId == item.OrganizationId && m.UserId == user.UserId && m.RemovedAt == null, ct)) continue;
            invitations.AddRange(await db.Invitations
                .Where(i => i.Id == item.Id)
                .Select(i => new MyInvitation(i.Id, i.Organization.Name, i.InvitedBy.DisplayName, i.Role,
                    i.Customer == null ? null : i.Customer.Name, i.ExpiresAt))
                .ToListAsync(ct));
        }
        user.LeaveOrganization();
        return invitations;
    }

    public async Task<Result<Guid>> AcceptByLinkAsync(string? token, CancellationToken ct)
    {
        if (!InvitationSecret.TryRead(token, out var organizationId, out var hash)) return Error.InvitationEnded;
        return await JoinAsync(organizationId, i => i.SecretHash == hash, ct);
    }

    public async Task<Result<Guid>> AcceptMineAsync(Guid invitationId, CancellationToken ct)
    {
        var organizationId = await db.Invitations
            .IgnoreQueryFilters() // From any organization, but only to this email.
            .Where(i => i.Id == invitationId && i.Email == user.SignInEmail)
            .Select(i => (Guid?)i.OrganizationId)
            .SingleOrDefaultAsync(ct);
        return organizationId is { } id ? await JoinAsync(id, i => i.Id == invitationId, ct) : Error.InvitationEnded;
    }

    private async Task<Result<Guid>> JoinAsync(Guid organizationId, Expression<Func<Invitation, bool>> which, CancellationToken ct)
    {
        user.UseOrganization(organizationId);
        return await db.InTransactionAsync<Guid>(async () =>
        {
            var invitation = await db.LockedInvitations(organizationId).Include(i => i.Projects).SingleOrDefaultAsync(which, ct);
            if (invitation is null) return Error.InvitationEnded;
            var membership = await db.Memberships.SingleOrDefaultAsync(m => m.OrganizationId == organizationId && m.UserId == user.UserId, ct);
            var isMember = membership is { RemovedAt: null };
            // A double click by the same person is fine, as long as they still belong here.
            if (invitation.AcceptedByUserId == user.UserId && isMember) return organizationId;
            var now = clock.GetUtcNow();
            if (!invitation.IsOpen(now)) return Error.InvitationEnded;
            if (user.SignInEmail is null) return new Error(ErrorKind.EmailMissing,
                "Your sign-in did not include your email address, so this invitation could not be checked. "
                + "Sign out and sign in again. If it happens again, contact Nodbill.");
            if (!invitation.IsFor(user.SignInEmail)) return new Error(ErrorKind.WrongPerson, "This invitation is for another person");
            if (isMember) return Error.Conflict("You are already in this organization.");

            if (membership is null) db.Memberships.Add(membership = new Membership { Id = Guid.CreateVersion7(), OrganizationId = organizationId, UserId = user.UserId });
            membership.JoinWith(invitation, now);
            foreach (var project in invitation.Projects)
                db.ProjectAccess.Add(new ProjectAccess { OrganizationId = organizationId, ProjectId = project.ProjectId, MembershipId = membership.Id, AddedAt = now });
            invitation.Accept(user.UserId, now);
            audit.Record("invitation.accepted", invitation.Id);
            return organizationId;
        }, ct);
    }
}
