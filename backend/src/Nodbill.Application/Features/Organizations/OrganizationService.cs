using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Organizations;

public class OrganizationService(
    UserContext user,
    ProjectAuthorizer access,
    INodbillDb db,
    AuditLog audit,
    TimeProvider clock) : IOrganizationService
{
    public async Task<Result<Guid>> CreateAsync(string? name, CancellationToken ct)
    {
        name = name?.Trim() ?? "";
        if (name.Length is 0 or > 200) return Error.Invalid("Enter an organization name of up to 200 characters.");
        var now = clock.GetUtcNow();
        var organization = new Organization { Id = Guid.CreateVersion7(), Name = name, CreatedAt = now, CreatedByUserId = user.UserId };
        var membership = new Membership
        {
            Id = Guid.CreateVersion7(), OrganizationId = organization.Id, Organization = organization,
            UserId = user.UserId, Role = Role.Owner, JoinedAt = now,
        };

        user.UseOrganization(organization.Id);
        db.Memberships.Add(membership);
        audit.Record("organization.created", organization.Id);
        if (await db.TryAddOrganizationAsync(organization, ct)) return organization.Id;

        // Outside any organization, a person sees only the organizations they belong to.
        user.LeaveOrganization();
        var existing = await db.Memberships
            .IgnoreQueryFilters()
            .Where(m => m.UserId == user.UserId && m.RemovedAt == null)
            .Where(m => m.Organization.CreatedByUserId == user.UserId && m.Organization.Name == name)
            .Select(m => (Guid?)m.OrganizationId)
            .SingleOrDefaultAsync(ct);
        return existing is { } id ? id : Error.Conflict("You have already created an organization.");
    }

    public async Task<OrganizationResult> GetAsync(CancellationToken ct) => new(user.CurrentOrganizationId, user.Membership.Organization.Name,
        user.Role, user.Membership.Customer?.Name, await access.VisibleProjects().CountAsync(p => p.ArchivedAt == null, ct));
}
