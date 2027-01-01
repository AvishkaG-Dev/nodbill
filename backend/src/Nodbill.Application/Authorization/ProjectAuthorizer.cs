using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;
using Nodbill.Domain.Requests;

namespace Nodbill.Application.Authorization;

/// <summary>Which projects the person may open. The only project query that services should start from.</summary>
public class ProjectAuthorizer(INodbillDb db, IUserContext user)
{
    public IQueryable<Project> VisibleProjects()
    {
        var (membershipId, all) = (user.Membership.Id, user.Role.SeesAllProjects());
        return db.Projects.Where(p => all || db.ProjectAccess.Any(a => a.ProjectId == p.Id && a.MembershipId == membershipId));
    }

    /// <summary>A request follows its project.</summary>
    public IQueryable<ChangeRequest> VisibleRequests()
    {
        var projects = VisibleProjects();
        return db.ChangeRequests.Where(r => projects.Any(p => p.Id == r.ProjectId));
    }

    /// <summary>A customer sees only the tasks that were shared.</summary>
    public IQueryable<ProjectTask> VisibleTasks()
    {
        var (projects, isCustomer) = (VisibleProjects(), user.Role.IsCustomer());
        return db.Tasks.Where(t => projects.Any(p => p.Id == t.ProjectId) && (!isCustomer || t.CustomerCanSee));
    }

    /// <summary>A project whose people the caller may change. "Not allowed" is used only if they can already see the project.</summary>
    public async Task<Result<Project>> ManagedProjectAsync(Guid projectId, CancellationToken ct)
    {
        var project = await VisibleProjects().AsNoTracking().SingleOrDefaultAsync(p => p.Id == projectId, ct);
        if (project is null) return Error.NotAvailable;
        return user.Role.CanManageProjectPeople() ? project : Error.NotAllowed;
    }
}
