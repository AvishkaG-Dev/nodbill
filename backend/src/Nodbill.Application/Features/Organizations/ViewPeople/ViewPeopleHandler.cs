using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Organizations.ViewPeople;

public record ProjectRef(Guid Id, string Name);
public record PersonResult(Guid MembershipId, string Name, string? Email, Role Role, string? CustomerName, List<ProjectRef> Projects, bool CanChange);
public record CustomerResult(Guid Id, string Name, List<ProjectRef> Projects);
public record InvitationResult(Guid Id, string Email, Role Role, string? CustomerName, DateTimeOffset ExpiresAt);

/// <summary>The Team page. Owners and admins only.</summary>
public class ViewPeopleHandler(ProjectAuthorizer access, INodbillDb db, TimeProvider clock)
{
    public async Task<Result<List<PersonResult>>> PeopleAsync(CancellationToken ct)
    {
        if (!access.Me.Role.SeesAllProjects()) return Error.NotAllowed;
        var rows = await db.Memberships.Where(m => m.OrganizationId == access.OrganizationId && m.RemovedAt == null)
            .OrderBy(m => m.JoinedAt).ThenBy(m => m.User.DisplayName)
            .Select(m => new
            {
                m.Id, m.User.DisplayName, m.User.Email, m.Role, Customer = m.Customer == null ? null : m.Customer.Name,
                Projects = db.ProjectAccess.Where(a => a.MembershipId == m.Id && a.Project.ArchivedAt == null)
                    .OrderBy(a => a.Project.Name).Select(a => new ProjectRef(a.ProjectId, a.Project.Name)).ToList(),
            }).ToListAsync(ct);
        return rows.Select(m => new PersonResult(m.Id, m.DisplayName, m.Email, m.Role, m.Customer, m.Projects, access.Me.CanChange(m.Id, m.Role))).ToList();
    }

    public async Task<Result<List<CustomerResult>>> CustomersAsync(CancellationToken ct)
    {
        if (!access.Me.Role.SeesAllProjects()) return Error.NotAllowed;
        return await db.Customers.Where(c => c.OrganizationId == access.OrganizationId).OrderBy(c => c.Name)
            .Select(c => new CustomerResult(c.Id, c.Name, db.Projects.Where(p => p.CustomerId == c.Id && p.ArchivedAt == null)
                .OrderBy(p => p.Name).Select(p => new ProjectRef(p.Id, p.Name)).ToList())).ToListAsync(ct);
    }

    public async Task<Result<List<InvitationResult>>> InvitationsAsync(CancellationToken ct)
    {
        if (!access.Me.Role.SeesAllProjects()) return Error.NotAllowed;
        var now = clock.GetUtcNow();
        return await db.Invitations.Where(i => i.OrganizationId == access.OrganizationId && i.AcceptedAt == null && i.RevokedAt == null && i.ExpiresAt > now)
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new InvitationResult(i.Id, i.Email, i.Role, i.Customer == null ? null : i.Customer.Name, i.ExpiresAt)).ToListAsync(ct);
    }
}
