using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Messaging;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Application.Features.Organizations.ViewPeople;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Organizations.SendInvitation;

public record SendInvitationCommand(string Email, Role Role, Guid? CustomerId, IReadOnlyCollection<Guid> ProjectIds);

public class SendInvitationHandler(ProjectAuthorizer access, INodbillDb db, IInvitationSender sender, TimeProvider clock)
{
    public async Task<Result<InvitationResult>> HandleAsync(SendInvitationCommand command, CancellationToken ct)
    {
        if (!access.Me.Role.SeesAllProjects() || !access.Me.CanGive(command.Role)) return Error.NotAllowed;
        var email = command.Email.Trim().ToLowerInvariant();
        if (email.Length > 320 || !MailAddress.TryCreate(email, out var address) || address.Address != email) return Error.Invalid("Enter an email address, such as name@example.com.");
        if (command.Role.IsCustomer() != command.CustomerId.HasValue) return Error.Invalid("Choose a customer for customer people only.");
        if (!sender.IsReady) return new Error(ErrorKind.EmailNotReady, "Invitations cannot be sent yet, because email is not set up.");

        string? customerName = null;
        if (command.CustomerId is { } customerId)
        {
            customerName = await db.Customers.Where(c => c.OrganizationId == access.OrganizationId && c.Id == customerId).Select(c => c.Name).SingleOrDefaultAsync(ct);
            if (customerName is null) return Error.Invalid("Choose a customer from the list.");
        }
        var projectIds = command.Role.SeesAllProjects() ? [] : command.ProjectIds.Distinct().ToList();
        var usable = await access.VisibleProjects().CountAsync(p => projectIds.Contains(p.Id) && (command.CustomerId == null || p.CustomerId == command.CustomerId), ct);
        if (usable != projectIds.Count) return Error.Invalid("One of these projects cannot be used for this person.");

        var (secret, hash) = InvitationSecret.Create();
        var now = clock.GetUtcNow();
        var saved = await db.InTransactionAsync<Invitation>(async () =>
        {
            await db.LockOrganizationAsync(access.OrganizationId, ct);
            // Looks only inside this agency. It must never reveal that someone belongs to another one.
            if (await db.Memberships.AnyAsync(m => m.OrganizationId == access.OrganizationId && m.RemovedAt == null && m.User.Email == email, ct))
                return Error.Conflict("This person is already in your organization.");
            foreach (var old in await db.LockedInvitations(access.OrganizationId).Where(i => i.Email == email && i.AcceptedAt == null && i.RevokedAt == null).ToListAsync(ct))
                old.RevokedAt = now;
            var invitation = new Invitation
            {
                Id = Guid.CreateVersion7(), OrganizationId = access.OrganizationId, Email = email, Role = command.Role, CustomerId = command.CustomerId,
                SecretHash = hash, InvitedByUserId = access.Me.UserId, CreatedAt = now, ExpiresAt = now + Invitation.Lifetime,
                Projects = [.. projectIds.Select(id => new InvitationProject { OrganizationId = access.OrganizationId, ProjectId = id })],
            };
            db.Invitations.Add(invitation);
            access.Record("invitation.sent", invitation.Id, detail: command.Role.ToString());
            return invitation;
        }, ct);
        if (saved.Error is { } error) return error;

        var inviter = await db.Users.Where(u => u.Id == access.Me.UserId).Select(u => u.DisplayName).SingleAsync(ct);
        await sender.SendAsync(new InvitationEmail(email, access.Me.Organization.Name, inviter, access.OrganizationId, secret, saved.Value!.ExpiresAt), ct);
        return new InvitationResult(saved.Value.Id, email, command.Role, customerName, saved.Value.ExpiresAt);
    }
}
