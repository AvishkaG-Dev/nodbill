using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;

namespace Nodbill.Application.Features.Projects;

public class ProjectPeopleService(IUserContext user, ProjectAuthorizer access, INodbillDb db, OpenTasks tasks, AuditLog audit, TimeProvider clock) : IProjectPeopleService
{
    public async Task<Result<ProjectPeopleResult>> ListAsync(Guid projectId, CancellationToken ct)
    {
        if (user.Role.IsCustomer() || !await access.VisibleProjects().AnyAsync(p => p.Id == projectId, ct)) return Error.NotAvailable;
        var rows = await db.Memberships.Where(m => m.RemovedAt == null
                && (m.Role == Role.Owner || m.Role == Role.Admin || db.ProjectAccess.Any(a => a.ProjectId == projectId && a.MembershipId == m.Id)))
            .OrderBy(m => m.JoinedAt).ThenBy(m => m.User.DisplayName).Select(m => new { m.Id, m.User.DisplayName, m.Role }).ToListAsync(ct);
        var canManage = user.Role.CanManageProjectPeople();
        return new ProjectPeopleResult([.. rows.Select(m => new ProjectPersonResult(m.Id, m.DisplayName, m.Role, m.Role.SeesAllProjects(),
            canManage && !m.Role.SeesAllProjects() && m.Id != user.Membership.Id))], canManage);
    }

    public async Task<Result<List<CandidateResult>>> ListCandidatesAsync(Guid projectId, CancellationToken ct)
    {
        var project = await access.ManagedProjectAsync(projectId, ct);
        if (project.Error is { } error) return error;
        return await CandidatesFor(project.Value!).OrderBy(m => m.User.DisplayName)
            .Select(m => new CandidateResult(m.Id, m.User.DisplayName, m.Role)).ToListAsync(ct);
    }

    public async Task<Result<Done>> AddAsync(GrantAccessCommand command, CancellationToken ct)
    {
        var project = await access.ManagedProjectAsync(command.ProjectId, ct);
        if (project.Error is { } error) return error;
        var ids = command.MembershipIds.Distinct().ToList();
        if (ids.Count is 0 or > 100) return Error.Invalid("Choose at least one person.");

        return await db.InTransactionAsync<Done>(async () =>
        {
            await db.LockOrganizationAsync(user.CurrentOrganizationId, ct);
            var already = await db.ProjectAccess.Where(a => a.ProjectId == command.ProjectId && ids.Contains(a.MembershipId)).Select(a => a.MembershipId).ToListAsync(ct);
            var add = ids.Except(already).ToList();
            var allowed = await CandidatesFor(project.Value!).Where(m => add.Contains(m.Id)).Select(m => m.Id).ToListAsync(ct);
            if (allowed.Count != add.Count) return Error.Invalid("One of these people cannot be added to this project.");
            foreach (var id in allowed)
            {
                db.ProjectAccess.Add(new ProjectAccess
                {
                    OrganizationId = user.CurrentOrganizationId, ProjectId = command.ProjectId, MembershipId = id, AddedAt = clock.GetUtcNow(),
                });
                audit.Record("project.person_added", id, command.ProjectId);
            }
            return new Done();
        }, ct);
    }

    public async Task<Result<Done>> RemoveAsync(Guid projectId, Guid membershipId, CancellationToken ct)
    {
        var project = await access.ManagedProjectAsync(projectId, ct);
        if (project.Error is { } error) return error;
        if (membershipId == user.Membership.Id) return Error.Invalid("You cannot remove yourself. Ask an owner or admin.");
        return await db.InTransactionAsync<Done>(async () =>
        {
            await db.LockOrganizationAsync(user.CurrentOrganizationId, ct);
            var row = await db.ProjectAccess.SingleOrDefaultAsync(
                a => a.ProjectId == projectId && a.MembershipId == membershipId, ct);
            if (row is null) return new Done();
            db.ProjectAccess.Remove(row);
            await tasks.ReleaseAsync(membershipId, projectId, ct);
            audit.Record("project.person_removed", membershipId, projectId);
            return new Done();
        }, ct);
    }

    /// <summary>People who could be added: staff without access, and contacts of this project's own customer.</summary>
    private IQueryable<Membership> CandidatesFor(Project project) => db.Memberships.Where(m =>
        m.RemovedAt == null && m.Role != Role.Owner && m.Role != Role.Admin
        && (m.CustomerId == null || m.CustomerId == project.CustomerId)
        && !db.ProjectAccess.Any(a => a.ProjectId == project.Id && a.MembershipId == m.Id));
}
