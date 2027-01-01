using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Common;
using Nodbill.Application.Features.Projects;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.People;

public class PeopleService(IUserContext user, INodbillDb db, OpenTasks tasks, AuditLog audit, TimeProvider clock) : IPeopleService
{
    public async Task<Result<List<PersonResult>>> ListAsync(CancellationToken ct)
    {
        if (!user.Role.SeesAllProjects()) return Error.NotAllowed;
        var rows = await db.Memberships.Where(m => m.RemovedAt == null)
            .OrderBy(m => m.JoinedAt).ThenBy(m => m.User.DisplayName)
            .Select(m => new
            {
                m.Id, m.User.DisplayName, m.User.Email, m.Role, Customer = m.Customer == null ? null : m.Customer.Name,
                Projects = db.ProjectAccess.Where(a => a.MembershipId == m.Id && a.Project.ArchivedAt == null)
                    .OrderBy(a => a.Project.Name).Select(a => new ProjectRef(a.ProjectId, a.Project.Name)).ToList(),
            }).ToListAsync(ct);
        return rows.Select(m => new PersonResult(m.Id, m.DisplayName, m.Email, m.Role, m.Customer, m.Projects, user.Membership.CanChange(m.Id, m.Role))).ToList();
    }

    public async Task<Result<Done>> ChangeRoleAsync(Guid membershipId, Role role, CancellationToken ct)
    {
        if (!user.Role.SeesAllProjects() || !user.Membership.CanGive(role)) return Error.NotAllowed;
        return await db.InTransactionAsync<Done>(async () =>
        {
            var found = await FindToChangeAsync(membershipId, ct);
            if (found.Error is { } error) return error;
            var person = found.Value!;
            if (person.Role.IsCustomer() != role.IsCustomer()) return Error.Invalid("A customer cannot become staff, or the other way round. Send a new invitation.");
            if (person.Role == role) return new Done();
            audit.Record("person.role_changed", person.Id, detail: $"{person.Role} to {role}");
            person.Role = role;
            await tasks.ReleaseAfterRoleChangeAsync(person.Id, role, ct);
            return new Done();
        }, ct);
    }

    public async Task<Result<Done>> RemoveAsync(Guid membershipId, CancellationToken ct)
    {
        if (!user.Role.SeesAllProjects()) return Error.NotAllowed;
        return await db.InTransactionAsync<Done>(async () =>
        {
            var found = await FindToChangeAsync(membershipId, ct);
            if (found.Error is { } error) return error;
            found.Value!.RemovedAt = clock.GetUtcNow();
            // Coming back later must not bring old project access with it.
            db.ProjectAccess.RemoveRange(await db.ProjectAccess.Where(a => a.MembershipId == membershipId).ToListAsync(ct));
            await tasks.ReleaseAsync(membershipId, null, ct);
            audit.Record("person.removed", membershipId);
            return new Done();
        }, ct);
    }

    /// <summary>
    /// Finds someone the caller may change, after locking the organization. Reads the caller again inside the lock,
    /// so two owners removing each other at the same moment cannot both succeed.
    /// </summary>
    private async Task<Result<Membership>> FindToChangeAsync(Guid membershipId, CancellationToken ct)
    {
        await db.LockOrganizationAsync(user.CurrentOrganizationId, ct);
        var me = await db.Memberships.AsNoTracking().SingleOrDefaultAsync(m => m.Id == user.Membership.Id && m.RemovedAt == null, ct);
        if (me is null || !me.Role.SeesAllProjects()) return Error.NotAllowed;
        var person = await db.Memberships.SingleOrDefaultAsync(m => m.Id == membershipId && m.RemovedAt == null, ct);
        if (person is null) return Error.NotAvailable;
        return me.CanChange(person.Id, person.Role) ? person : Error.NotAllowed;
    }
}
