using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;

namespace Nodbill.Application.Features.Tasks;

public class TaskService(IUserContext user, ProjectAuthorizer access, INodbillDb db, AuditLog audit, TimeProvider clock) : ITaskService
{
    public Task<List<TaskResult>> ListAsync(Guid? projectId, CancellationToken ct)
    {
        var (isTeam, works, all, me) = (!user.Role.IsCustomer(), user.Role.CanDoWork(), user.Role.SeesAllHours(), user.UserId);
        var myId = user.Membership.Id;
        return access.VisibleTasks().Where(t => projectId == null || t.ProjectId == projectId)
            .OrderBy(t => t.DueDate == null).ThenBy(t => t.DueDate).ThenBy(t => t.CreatedAt)
            .Select(t => new TaskResult(t.Id, t.ProjectId, t.Project.Name, t.Title, t.Status, t.DueDate, t.CustomerCanSee,
                isTeam ? t.AssigneeId : null, isTeam ? t.Assignee!.User.DisplayName : null, isTeam ? t.PlannedHours : null,
                works ? db.TimeEntries.Where(e => e.TaskId == t.Id && e.RemovedAt == null && (all || e.UserId == me)).Sum(e => e.Hours) : null, t.AssigneeId == myId))
            .ToListAsync(ct);
    }

    public async Task<Result<Guid>> AddAsync(Guid projectId, SaveTaskCommand command, CancellationToken ct)
    {
        if (!await access.VisibleProjects().AnyAsync(p => p.Id == projectId, ct)) return Error.NotAvailable;
        if (!user.Role.CanManageProjects()) return Error.NotAllowed;
        return await db.InTransactionAsync<Guid>(async () =>
        {
            await db.LockOrganizationAsync(user.CurrentOrganizationId, ct);
            if (await CheckAsync(projectId, command, null, ct) is { } error) return error;
            var task = new ProjectTask { Id = Guid.CreateVersion7(), OrganizationId = user.CurrentOrganizationId, ProjectId = projectId, Title = "", CreatedAt = clock.GetUtcNow() };
            Apply(task, command);
            db.Tasks.Add(task);
            audit.Record("task.added", task.Id, projectId, task.Title);
            return task.Id;
        }, ct);
    }

    public Task<Result<Done>> ChangeAsync(Guid taskId, SaveTaskCommand command, CancellationToken ct) => WithTaskAsync(taskId, user.Role.CanManageProjects(), async task =>
    {
        if (await CheckAsync(task.ProjectId, command, task.AssigneeId, ct) is { } error) return error;
        var wasShared = task.CustomerCanSee;
        Apply(task, command);
        audit.Record("task.changed", task.Id, task.ProjectId, wasShared == task.CustomerCanSee ? task.Title : $"{task.Title}; {(task.CustomerCanSee ? "shared with customer" : "team only")}");
        return new Done();
    }, ct);

    public Task<Result<Done>> MoveAsync(Guid taskId, TaskState status, CancellationToken ct) => WithTaskAsync(taskId, user.Role.CanDoWork(), task =>
    {
        if (task.Status != status)
        {
            audit.Record("task.moved", task.Id, task.ProjectId, $"{task.Status} to {status}");
            task.Status = status;
        }
        return Task.FromResult<Result<Done>>(new Done());
    }, ct);

    public Task<Result<Done>> RemoveAsync(Guid taskId, CancellationToken ct) => WithTaskAsync(taskId, user.Role.CanManageProjects(), async task =>
    {
        // Removed hours count too: they are history.
        if (await db.TimeEntries.AnyAsync(e => e.TaskId == taskId, ct)) return Error.Conflict("This task has hours, so it cannot be removed. Mark it as done.");
        db.Tasks.Remove(task);
        audit.Record("task.removed", task.Id, task.ProjectId, task.Title);
        return new Done();
    }, ct);

    private async Task<Result<Done>> WithTaskAsync(Guid taskId, bool allowed, Func<ProjectTask, Task<Result<Done>>> change, CancellationToken ct)
    {
        if (!await access.VisibleTasks().AnyAsync(t => t.Id == taskId, ct)) return Error.NotAvailable;
        if (!allowed) return Error.NotAllowed;
        return await db.InTransactionAsync<Done>(async () =>
        {
            await db.LockOrganizationAsync(user.CurrentOrganizationId, ct);
            var task = await access.VisibleTasks().SingleOrDefaultAsync(t => t.Id == taskId, ct);
            return task is null ? Error.NotAvailable : await change(task);
        }, ct);
    }

    private async Task<Error?> CheckAsync(Guid projectId, SaveTaskCommand command, Guid? current, CancellationToken ct)
    {
        if ((command.Title?.Trim().Length ?? 0) is 0 or > 200) return Error.Invalid("Enter a name of up to 200 characters.");
        if (command.PlannedHours is { } hours && (hours is <= 0 or > 10_000 || !Money.IsAmount(hours))) return Error.Invalid("Enter planned hours between 0.01 and 10,000, with up to two decimals.");
        // A finished task may keep someone who has left.
        if (command.AssigneeId is not { } assignee || assignee == current) return null;
        var canOpen = await db.Memberships.AnyAsync(m => m.Id == assignee && m.RemovedAt == null && (m.Role == Role.Owner || m.Role == Role.Admin
            || ((m.Role == Role.Manager || m.Role == Role.TeamMember) && db.ProjectAccess.Any(a => a.ProjectId == projectId && a.MembershipId == m.Id))), ct);
        return canOpen ? null : Error.Invalid("This person does not work on the project. Add them to the project first.");
    }

    private static void Apply(ProjectTask task, SaveTaskCommand command) => (task.Title, task.AssigneeId, task.DueDate, task.PlannedHours, task.CustomerCanSee) =
        (command.Title!.Trim(), command.AssigneeId, command.DueDate, command.PlannedHours, command.CustomerCanSee);
}
