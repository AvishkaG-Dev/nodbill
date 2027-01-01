using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;
using Nodbill.Domain.Quotes;
using Nodbill.Domain.Requests;

namespace Nodbill.Application.Features.Time;

public class TimeService(IUserContext user, ProjectAuthorizer access, INodbillDb db, AuditLog audit, TimeProvider clock) : ITimeService
{
    private DateOnly Today => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);

    public async Task<Result<ProjectTimeResult>> GetProjectAsync(Guid projectId, CancellationToken ct)
    {
        var project = await access.VisibleProjects().AsNoTracking().SingleOrDefaultAsync(p => p.Id == projectId, ct);
        if (project is null) return Error.NotAvailable;
        var daysLeft = project.DueDate is { } due ? WorkingDays.Left(Today, due) : (int?)null;
        if (!user.Role.SeesAllHours())
        {
            var shared = user.Role.IsCustomer() && project.ShareHours ? await db.SharedHoursAsync(projectId, ct) : null;
            return new ProjectTimeResult(TimeBudget.Of(project.PlannedHours, shared), shared, project.DueDate, daysLeft, []);
        }
        var used = await Counted().Where(e => e.ProjectId == projectId && e.TaskId != null).SumAsync(e => e.Hours, ct);
        var extra = await db.QuoteDecisions.Where(d => d.ProjectId == projectId && d.Outcome == DecisionOutcome.Approved).OrderBy(d => d.Number)
            .Select(d => new ExtraWorkTime(d.RequestId, d.Number!.Value, d.Quote.Title, d.Quote.Hours, db.TimeEntries.Where(e => e.RequestId == d.RequestId && e.RemovedAt == null).Sum(e => e.Hours)))
            .ToListAsync(ct);
        return new ProjectTimeResult(TimeBudget.Of(project.PlannedHours, used), used, project.DueDate, daysLeft, extra);
    }

    public async Task<Result<List<ProjectBudgetResult>>> ListProjectsAsync(CancellationToken ct)
    {
        if (!user.Role.SeesAllHours()) return Error.NotAllowed;
        var rows = await access.VisibleProjects().Where(p => p.ArchivedAt == null && p.PlannedHours > 0)
            .Select(p => new { p.Id, p.Name, Customer = p.Customer.Name, p.PlannedHours, Used = db.TimeEntries.Where(e => e.ProjectId == p.Id && e.TaskId != null && e.RemovedAt == null).Sum(e => e.Hours) })
            .ToListAsync(ct);
        return rows.Select(p => new ProjectBudgetResult(p.Id, p.Name, p.Customer, new TimeBudget(p.PlannedHours!.Value, p.Used)))
            .OrderByDescending(p => p.Budget.Used / p.Budget.Planned).ThenBy(p => p.ProjectName).ToList();
    }

    public async Task<Result<List<TimeEntryResult>>> ListEntriesAsync(Guid? projectId, bool onlyMine, CancellationToken ct)
    {
        if (!user.Role.CanDoWork()) return Error.NotAllowed;
        var (me, all) = (user.UserId, user.Role.SeesAllHours());
        return await VisibleEntries().Where(e => (projectId == null || e.ProjectId == projectId) && (!onlyMine || e.UserId == me))
            .OrderByDescending(e => e.Date).ThenByDescending(e => e.AddedAt).Take(200)
            .Select(e => new TimeEntryResult(e.Id, e.ProjectId, e.Project.Name, e.TaskId, e.RequestId, e.Task != null ? e.Task.Title : e.Request!.Title,
                e.User.DisplayName, e.Hours, e.Date, e.Note, all || e.UserId == me))
            .ToListAsync(ct);
    }

    public async Task<Result<Guid>> AddAsync(AddTimeCommand command, CancellationToken ct)
    {
        if (!user.Role.CanDoWork()) return Error.NotAllowed;
        if (command.TaskId is null == command.RequestId is null) return Error.Invalid("Choose what you worked on.");
        if (command.Hours is <= 0 or > 24 || !Money.IsAmount(command.Hours)) return Error.Invalid("Enter hours between 0.01 and 24, such as 1.5.");
        // East of UTC the next day has already started.
        if (command.Date > Today.AddDays(1) || command.Date < Today.AddYears(-1)) return Error.Invalid("Choose a date in the past year, up to today.");
        var note = command.Note?.Trim() ?? "";
        if (note.Length > TimeEntry.MaxNote) return Error.Invalid("Keep the note under 500 characters.");

        return await db.InTransactionAsync<Guid>(async () =>
        {
            // Removing a task waits for the same lock, so it cannot disappear in between.
            await db.LockOrganizationAsync(user.CurrentOrganizationId, ct);
            Guid? projectId;
            if (command.TaskId is { } taskId)
                projectId = await access.VisibleTasks().Where(t => t.Id == taskId).Select(t => (Guid?)t.ProjectId).SingleOrDefaultAsync(ct);
            else
            {
                var request = await access.VisibleRequests().AsNoTracking().SingleOrDefaultAsync(r => r.Id == command.RequestId, ct);
                if (request is not null && request.Status is not (RequestStatus.InProgress or RequestStatus.Done)) return Error.Conflict("Start the extra work before you add hours to it.");
                projectId = request?.ProjectId;
            }
            if (projectId is null) return Error.NotAvailable;
            var entry = new TimeEntry
            {
                Id = Guid.CreateVersion7(), OrganizationId = user.CurrentOrganizationId, ProjectId = projectId.Value, TaskId = command.TaskId, RequestId = command.RequestId,
                UserId = user.UserId, Hours = command.Hours, Date = command.Date, Note = note, AddedAt = clock.GetUtcNow(),
            };
            db.TimeEntries.Add(entry);
            audit.Record("time.added", entry.Id, projectId, Detail(entry));
            return entry.Id;
        }, ct);
    }

    public async Task<Result<Done>> RemoveAsync(Guid entryId, CancellationToken ct)
    {
        if (!user.Role.CanDoWork()) return Error.NotAllowed;
        return await db.InTransactionAsync<Done>(async () =>
        {
            await db.LockOrganizationAsync(user.CurrentOrganizationId, ct);
            // Someone else's hours look the same as hours that do not exist.
            if (await VisibleEntries().SingleOrDefaultAsync(e => e.Id == entryId, ct) is not { } entry) return Error.NotAvailable;
            (entry.RemovedAt, entry.RemovedByUserId) = (clock.GetUtcNow(), user.UserId);
            audit.Record("time.removed", entry.Id, entry.ProjectId, Detail(entry));
            return new Done();
        }, ct);
    }

    private IQueryable<TimeEntry> Counted() => db.TimeEntries.Where(e => e.RemovedAt == null);

    private IQueryable<TimeEntry> VisibleEntries()
    {
        var (projects, me, all) = (access.VisibleProjects(), user.UserId, user.Role.SeesAllHours());
        return Counted().Where(e => projects.Any(p => p.Id == e.ProjectId) && (all || e.UserId == me));
    }

    private static string Detail(TimeEntry entry) => string.Create(CultureInfo.InvariantCulture, $"{entry.Hours:0.00} hours on {entry.Date:yyyy-MM-dd}");
}
