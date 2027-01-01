using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Application.Features.Projects.ProjectPeople;
using Nodbill.Domain.Projects;

namespace Nodbill.Application.Features.Projects.GrantAccess;

public record GrantAccessCommand(Guid ProjectId, IReadOnlyCollection<Guid> MembershipIds);

public class GrantAccessHandler(ProjectAuthorizer access, INodbillDb db, TimeProvider clock)
{
    public async Task<Result<Done>> HandleAsync(GrantAccessCommand command, CancellationToken ct)
    {
        var project = await access.ManagedProjectAsync(command.ProjectId, ct);
        if (project.Error is { } error) return error;
        var ids = command.MembershipIds.Distinct().ToList();
        if (ids.Count is 0 or > 100) return Error.Invalid("Choose at least one person.");

        return await db.InTransactionAsync<Done>(async () =>
        {
            await db.LockOrganizationAsync(access.OrganizationId, ct);
            var already = await db.ProjectAccess.Where(a => a.ProjectId == command.ProjectId && ids.Contains(a.MembershipId)).Select(a => a.MembershipId).ToListAsync(ct);
            var add = ids.Except(already).ToList();
            var allowed = await ProjectPeopleHandler.CandidatesFor(db, project.Value!).Where(m => add.Contains(m.Id)).Select(m => m.Id).ToListAsync(ct);
            if (allowed.Count != add.Count) return Error.Invalid("One of these people cannot be added to this project.");
            foreach (var id in allowed)
            {
                db.ProjectAccess.Add(new ProjectAccess { OrganizationId = access.OrganizationId, ProjectId = command.ProjectId, MembershipId = id, AddedAt = clock.GetUtcNow() });
                access.Record("project.person_added", id, command.ProjectId);
            }
            return new Done();
        }, ct);
    }
}
