using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Messaging;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Invitations;

public class InvitationService(
    IUserContext user,
    ProjectAuthorizer access,
    INodbillDb db,
    IInvitationSender sender,
    AuditLog audit,
    TimeProvider clock) : IInvitationService
{
    public async Task<Result<List<InvitationResult>>> ListAsync(CancellationToken ct)
    {
        if (!user.Role.SeesAllProjects()) return Error.NotAllowed;
        var now = clock.GetUtcNow();
        return await db.Invitations.Where(i => i.AcceptedAt == null && i.RevokedAt == null && i.ExpiresAt > now)
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new InvitationResult(i.Id, i.Email, i.Role, i.Customer == null ? null : i.Customer.Name, i.ExpiresAt)).ToListAsync(ct);
    }

    public async Task<Result<InvitationResult>> SendAsync(SendInvitationCommand command, CancellationToken ct)
    {
        if (!user.Role.SeesAllProjects() || !user.Membership.CanGive(command.Role)) return Error.NotAllowed;
        var email = command.Email.Trim().ToLowerInvariant();
        if (email.Length > 320 || !MailAddress.TryCreate(email, out var address) || address.Address != email)
            return Error.Invalid("Enter an email address, such as name@example.com.");
        if (command.Role.IsCustomer() != command.CustomerId.HasValue) return Error.Invalid("Choose a customer for customer people only.");
        if (!sender.IsReady) return new Error(ErrorKind.EmailNotReady, "Invitations cannot be sent yet, because email is not set up.");

        string? customerName = null;
        if (command.CustomerId is { } customerId)
        {
            customerName = await db.Customers.Where(c => c.Id == customerId).Select(c => c.Name).SingleOrDefaultAsync(ct);
            if (customerName is null) return Error.Invalid("Choose a customer from the list.");
        }
        var projectIds = command.Role.SeesAllProjects() ? [] : command.ProjectIds.Distinct().ToList();
        var usable = await access.VisibleProjects().CountAsync(p => projectIds.Contains(p.Id) && (command.CustomerId == null || p.CustomerId == command.CustomerId), ct);
        if (usable != projectIds.Count) return Error.Invalid("One of these projects cannot be used for this person.");

        var (secret, hash) = InvitationSecret.Create();
        var now = clock.GetUtcNow();
        var saved = await db.InTransactionAsync<Invitation>(async () =>
        {
            await db.LockOrganizationAsync(user.CurrentOrganizationId, ct);
            // Looks only inside this organization. It must never reveal that someone belongs to another one.
            if (await db.Memberships.AnyAsync(m => m.RemovedAt == null && m.User.Email == email, ct))
                return Error.Conflict("This person is already in your organization.");
            var replaced = await db.LockedInvitations(user.CurrentOrganizationId)
                .Where(i => i.Email == email && i.AcceptedAt == null && i.RevokedAt == null)
                .ToListAsync(ct);
            foreach (var old in replaced) old.RevokedAt = now;
            var invitation = new Invitation
            {
                Id = Guid.CreateVersion7(), OrganizationId = user.CurrentOrganizationId, Email = email, Role = command.Role, CustomerId = command.CustomerId,
                SecretHash = hash, InvitedByUserId = user.UserId, CreatedAt = now, ExpiresAt = now + Invitation.Lifetime,
                Projects = [.. projectIds.Select(id => new InvitationProject { OrganizationId = user.CurrentOrganizationId, ProjectId = id })],
            };
            db.Invitations.Add(invitation);
            audit.Record("invitation.sent", invitation.Id, detail: command.Role.ToString());
            return invitation;
        }, ct);
        if (saved.Error is { } error) return error;

        var sent = await sender.SendAsync(new InvitationEmail(
            email, user.Membership.Organization.Name, user.DisplayName, user.CurrentOrganizationId, secret, saved.Value!.ExpiresAt), ct);
        // Sending again replaces this invitation, so trying once more is safe.
        if (!sent) return new Error(ErrorKind.EmailFailed, "The invitation was saved, but the email could not be sent. Please send it again in a minute.");
        return new InvitationResult(saved.Value.Id, email, command.Role, customerName, saved.Value.ExpiresAt);
    }

    public async Task<Result<Done>> CancelAsync(Guid invitationId, CancellationToken ct)
    {
        if (!user.Role.SeesAllProjects()) return Error.NotAllowed;
        return await db.InTransactionAsync<Done>(async () =>
        {
            var invitation = await db.LockedInvitations(user.CurrentOrganizationId).SingleOrDefaultAsync(i => i.Id == invitationId, ct);
            if (invitation is null) return Error.NotAvailable;
            if (invitation.AcceptedAt is not null) return Error.Conflict("This invitation was already used. Remove the person instead.");
            if (invitation.RevokedAt is not null) return new Done();
            invitation.RevokedAt = clock.GetUtcNow();
            audit.Record("invitation.cancelled", invitation.Id);
            return new Done();
        }, ct);
    }
}
