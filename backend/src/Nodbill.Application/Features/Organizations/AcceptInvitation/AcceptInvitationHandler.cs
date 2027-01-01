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

/// <summary>Needs both: the secret, which was sent only to the invited inbox, and a sign-in with that same email.</summary>
public class AcceptInvitationHandler(UserDirectory users, INodbillDb db, AccessScope scope, ICurrentActor actor, TimeProvider clock)
{
    public async Task<Result<Guid>> HandleAsync(string? token, CancellationToken ct)
    {
        var user = await users.ResolveAsync(ct);
        if (!InvitationSecret.TryRead(token, out var organizationId, out var hash)) return Error.InvitationEnded;
        scope.OrganizationId = organizationId;

        return await db.InTransactionAsync<Guid>(async () =>
        {
            var invitation = await db.LockedInvitations(organizationId).Include(i => i.Projects).SingleOrDefaultAsync(i => i.SecretHash == hash, ct);
            if (invitation is null) return Error.InvitationEnded;
            var membership = await db.Memberships.SingleOrDefaultAsync(m => m.OrganizationId == organizationId && m.UserId == user.Id, ct);
            var isMember = membership is { RemovedAt: null };
            // A double click by the same person is fine, as long as they still belong here.
            if (invitation.AcceptedByUserId == user.Id && isMember) return organizationId;
            var now = clock.GetUtcNow();
            if (!invitation.IsOpen(now)) return Error.InvitationEnded;
            if (!invitation.IsFor(actor.Email)) return new Error(ErrorKind.WrongPerson, "This invitation is for another person");
            if (isMember) return Error.Conflict("You are already in this organization.");

            if (membership is null) db.Memberships.Add(membership = new Membership { Id = Guid.CreateVersion7(), OrganizationId = organizationId, UserId = user.Id });
            membership.JoinWith(invitation, now);
            foreach (var project in invitation.Projects)
                db.ProjectAccess.Add(new ProjectAccess { OrganizationId = organizationId, ProjectId = project.ProjectId, MembershipId = membership.Id, AddedAt = now });
            invitation.Accept(user.Id, now);
            db.AuditEvents.Add(new AuditEvent { OrganizationId = organizationId, ActorUserId = user.Id, Action = "invitation.accepted", SubjectId = invitation.Id, OccurredAt = now });
            return organizationId;
        }, ct);
    }
}
