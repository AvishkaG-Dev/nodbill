using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Common;
using Nodbill.Domain.Common;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;

namespace Nodbill.Application.Authorization;

/// <summary>The checked caller, and the only project query that use cases should start from.</summary>
public class ProjectAuthorizer(INodbillDb db, AccessScope scope, TimeProvider clock)
{
    /// <summary>Throws if the agency was never opened, so a forgotten check fails closed.</summary>
    public Membership Me => scope.Membership ?? throw new InvalidOperationException("Access was not checked for this request.");
    public Guid OrganizationId => Me.OrganizationId;

    public IQueryable<Project> VisibleProjects()
    {
        var (organizationId, meId, all) = (OrganizationId, Me.Id, Me.Role.SeesAllProjects());
        return db.Projects.Where(p => p.OrganizationId == organizationId
            && (all || db.ProjectAccess.Any(a => a.ProjectId == p.Id && a.MembershipId == meId)));
    }

    /// <summary>A project whose people the caller may change. "Not allowed" is used only if they can already see the project.</summary>
    public async Task<Result<Project>> ManagedProjectAsync(Guid projectId, CancellationToken ct)
    {
        var project = await VisibleProjects().AsNoTracking().SingleOrDefaultAsync(p => p.Id == projectId, ct);
        if (project is null) return Error.NotAvailable;
        return Me.Role.CanManageProjectPeople() ? project : Error.NotAllowed;
    }

    public void Record(string action, Guid subjectId, Guid? projectId = null, string? detail = null) => db.AuditEvents.Add(new AuditEvent
    {
        OrganizationId = OrganizationId, ActorUserId = Me.UserId, Action = action, SubjectId = subjectId,
        ProjectId = projectId, Detail = detail, OccurredAt = clock.GetUtcNow(),
    });
}
