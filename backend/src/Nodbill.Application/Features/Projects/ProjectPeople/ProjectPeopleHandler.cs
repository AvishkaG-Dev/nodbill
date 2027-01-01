using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;

namespace Nodbill.Application.Features.Projects.ProjectPeople;

public record ProjectPersonResult(Guid MembershipId, string Name, Role Role, bool SeesAllProjects, bool CanRemove);
public record ProjectPeopleResult(List<ProjectPersonResult> People, bool CanAdd);
public record CandidateResult(Guid MembershipId, string Name, Role Role);

public class ProjectPeopleHandler(ProjectAuthorizer access, INodbillDb db)
{
    public async Task<Result<ProjectPeopleResult>> ListAsync(Guid projectId, CancellationToken ct)
    {
        if (access.Me.Role.IsCustomer() || !await access.VisibleProjects().AnyAsync(p => p.Id == projectId, ct)) return Error.NotAvailable;
        var rows = await db.Memberships.Where(m => m.OrganizationId == access.OrganizationId && m.RemovedAt == null
                && (m.Role == Role.Owner || m.Role == Role.Admin || db.ProjectAccess.Any(a => a.ProjectId == projectId && a.MembershipId == m.Id)))
            .OrderBy(m => m.JoinedAt).ThenBy(m => m.User.DisplayName).Select(m => new { m.Id, m.User.DisplayName, m.Role }).ToListAsync(ct);
        var canManage = access.Me.Role.CanManageProjectPeople();
        return new ProjectPeopleResult([.. rows.Select(m => new ProjectPersonResult(m.Id, m.DisplayName, m.Role, m.Role.SeesAllProjects(),
            canManage && !m.Role.SeesAllProjects() && m.Id != access.Me.Id))], canManage);
    }

    public async Task<Result<List<CandidateResult>>> CandidatesAsync(Guid projectId, CancellationToken ct)
    {
        var project = await access.ManagedProjectAsync(projectId, ct);
        if (project.Error is { } error) return error;
        return await CandidatesFor(db, project.Value!).OrderBy(m => m.User.DisplayName)
            .Select(m => new CandidateResult(m.Id, m.User.DisplayName, m.Role)).ToListAsync(ct);
    }

    /// <summary>People who could be added: staff without access, and contacts of this project's own customer.</summary>
    internal static IQueryable<Membership> CandidatesFor(INodbillDb db, Project project) => db.Memberships.Where(m =>
        m.OrganizationId == project.OrganizationId && m.RemovedAt == null && m.Role != Role.Owner && m.Role != Role.Admin
        && (m.CustomerId == null || m.CustomerId == project.CustomerId)
        && !db.ProjectAccess.Any(a => a.ProjectId == project.Id && a.MembershipId == m.Id));
}
