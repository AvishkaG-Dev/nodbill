using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Common;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Organizations.CreateOrganization;

/// <summary>A signed-in person registers their own organization and becomes its owner. One per person, so a repeated request is safe.</summary>
public class CreateOrganizationHandler(UserDirectory users, INodbillDb db, AccessScope scope, TimeProvider clock)
{
    public async Task<Result<Guid>> HandleAsync(string? name, CancellationToken ct)
    {
        name = name?.Trim() ?? "";
        if (name.Length is 0 or > 200) return Error.Invalid("Enter an organization name of up to 200 characters.");
        var user = await users.ResolveAsync(ct);
        var now = clock.GetUtcNow();
        var organization = new Organization { Id = Guid.CreateVersion7(), Name = name, CreatedAt = now, CreatedByUserId = user.Id };
        var membership = new Membership { Id = Guid.CreateVersion7(), OrganizationId = organization.Id, Organization = organization, UserId = user.Id, Role = Role.Owner, JoinedAt = now };

        scope.OrganizationId = organization.Id;
        db.Memberships.Add(membership);
        db.AuditEvents.Add(new AuditEvent { OrganizationId = organization.Id, ActorUserId = user.Id, Action = "organization.created", SubjectId = organization.Id, OccurredAt = now });
        if (await db.TryAddOrganizationAsync(organization, ct)) return organization.Id;

        // Outside any organization, a person sees only the organizations they belong to.
        scope.OrganizationId = null;
        var existing = await db.Memberships.Where(m => m.UserId == user.Id && m.RemovedAt == null && m.Organization.CreatedByUserId == user.Id && m.Organization.Name == name)
            .Select(m => (Guid?)m.OrganizationId).SingleOrDefaultAsync(ct);
        return existing is { } id ? id : Error.Conflict("You have already created an organization.");
    }
}
