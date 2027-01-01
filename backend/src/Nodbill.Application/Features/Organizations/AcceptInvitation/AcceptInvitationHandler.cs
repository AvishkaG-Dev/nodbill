using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Common;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;

namespace Nodbill.Application.Features.Organizations.AcceptInvitation;

public record InvitationPreview(string AgencyName, string InvitedBy, string Email, Role Role, string? CustomerName, DateTimeOffset ExpiresAt);

public class PreviewInvitationHandler(INodbillDb db, AccessScope scope, TimeProvider clock)
{
    public async Task<Result<InvitationPreview>> HandleAsync(string? token, CancellationToken ct)
    {
        if (!InvitationSecret.TryRead(token, out var organizationId, out var hash)) return Error.InvitationEnded;
        scope.OrganizationId = organizationId;
        var now = clock.GetUtcNow();
        var preview = await db.Invitations.Where(i => i.OrganizationId == organizationId && i.SecretHash == hash && i.AcceptedAt == null && i.RevokedAt == null && i.ExpiresAt > now)
            .Select(i => new InvitationPreview(i.Organization.Name, i.InvitedBy.DisplayName, i.Email, i.Role, i.Customer == null ? null : i.Customer.Name, i.ExpiresAt)).SingleOrDefaultAsync(ct);
        return preview is null ? Error.InvitationEnded : preview;
    }
}

/// <summary>Always needs a sign-in with the invited email, which Entra has checked, and a click by that person.</summary>
public class AcceptInvitationHandler(UserDirectory users, INodbillDb db, AccessScope scope, ICurrentActor actor, TimeProvider clock)
{
    public async Task<Result<Guid>> HandleAsync(string? token, CancellationToken ct)
    {
        var user = await users.ResolveAsync(ct);
        if (!InvitationSecret.TryRead(token, out var organizationId, out var hash)) return Error.InvitationEnded;
        return await AcceptAsync(user.Id, organizationId, i => i.SecretHash == hash, ct);
    }

    /// <summary>For an invitation the person found after signing in, without the link.</summary>
    public async Task<Result<Guid>> HandleAsync(Guid invitationId, CancellationToken ct)
    {
        var user = await users.ResolveAsync(ct);
        var organizationId = await db.Invitations.Where(i => i.Id == invitationId && i.Email == actor.Email).Select(i => (Guid?)i.OrganizationId).SingleOrDefaultAsync(ct);
        return organizationId is { } id ? await AcceptAsync(user.Id, id, i => i.Id == invitationId, ct) : Error.InvitationEnded;
    }

    private async Task<Result<Guid>> AcceptAsync(Guid userId, Guid organizationId, Expression<Func<Invitation, bool>> which, CancellationToken ct)
    {
        scope.OrganizationId = organizationId;
        return await db.InTransactionAsync<Guid>(async () =>
        {
            var invitation = await db.LockedInvitations(organizationId).Include(i => i.Projects).SingleOrDefaultAsync(which, ct);
            if (invitation is null) return Error.InvitationEnded;
            var membership = await db.Memberships.SingleOrDefaultAsync(m => m.OrganizationId == organizationId && m.UserId == userId, ct);
            var isMember = membership is { RemovedAt: null };
            // A double click by the same person is fine, as long as they still belong here.
            if (invitation.AcceptedByUserId == userId && isMember) return organizationId;
            var now = clock.GetUtcNow();
            if (!invitation.IsOpen(now)) return Error.InvitationEnded;
            if (actor.Email is null) return new Error(ErrorKind.EmailMissing, "Your sign-in did not include your email address, so this invitation could not be checked. Sign out and sign in again. If it happens again, contact Nodbill.");
            if (!invitation.IsFor(actor.Email)) return new Error(ErrorKind.WrongPerson, "This invitation is for another person");
            if (isMember) return Error.Conflict("You are already in this organization.");

            if (membership is null) db.Memberships.Add(membership = new Membership { Id = Guid.CreateVersion7(), OrganizationId = organizationId, UserId = userId });
            membership.JoinWith(invitation, now);
            foreach (var project in invitation.Projects)
                db.ProjectAccess.Add(new ProjectAccess { OrganizationId = organizationId, ProjectId = project.ProjectId, MembershipId = membership.Id, AddedAt = now });
            invitation.Accept(userId, now);
            db.AuditEvents.Add(new AuditEvent { OrganizationId = organizationId, ActorUserId = userId, Action = "invitation.accepted", SubjectId = invitation.Id, OccurredAt = now });
            return organizationId;
        }, ct);
    }
}
