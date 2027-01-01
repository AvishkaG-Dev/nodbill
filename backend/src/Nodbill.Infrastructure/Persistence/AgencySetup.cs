using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Messaging;
using Nodbill.Application.Features.Organizations;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Users;

namespace Nodbill.Infrastructure.Persistence;

/// <summary>During the pilot, the Nodbill operator creates each agency by command. Needs the owner connection.</summary>
public static class AgencySetup
{
    private static readonly Guid OperatorId = Guid.Parse("00000000-0000-4000-8000-0000000000ff");

    public static async Task<InvitationEmail> CreateAsync(NodbillDbContext db, string agencyName, string ownerEmail, DateTimeOffset now)
    {
        if (!await db.Users.AnyAsync(u => u.Id == OperatorId)) db.Users.Add(new User { Id = OperatorId, DisplayName = "Nodbill", CreatedAt = now });
        var agency = new Organization { Id = Guid.CreateVersion7(), Name = agencyName, CreatedAt = now };
        var (secret, hash) = InvitationSecret.Create();
        var email = ownerEmail.Trim().ToLowerInvariant();
        db.Organizations.Add(agency);
        db.Invitations.Add(new Invitation
        {
            Id = Guid.CreateVersion7(), OrganizationId = agency.Id, Email = email, Role = Role.Owner, SecretHash = hash,
            InvitedByUserId = OperatorId, CreatedAt = now, ExpiresAt = now + Invitation.Lifetime,
        });
        await db.SaveChangesAsync();
        return new InvitationEmail(email, agencyName, "Nodbill", agency.Id, secret, now + Invitation.Lifetime);
    }
}
