using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Projects;
using Nodbill.Domain.Quotes;

namespace Nodbill.Application.Features.Projects;

public class ProjectService(IUserContext user, ProjectAuthorizer access, INodbillDb db, AuditLog audit, TimeProvider clock) : IProjectService
{
    public Task<List<ProjectResult>> ListAsync(CancellationToken ct) => access.VisibleProjects()
        .Where(p => p.ArchivedAt == null)
        .OrderBy(p => p.DueDate).ThenBy(p => p.Name)
        .Select(p => new ProjectResult(p.Id, p.Name, p.Customer.Name, p.DueDate))
        .ToListAsync(ct);

    public async Task<Result<ProjectDetailsResult>> GetAsync(Guid projectId, CancellationToken ct)
    {
        var p = await access.VisibleProjects().AsNoTracking().Include(x => x.Customer).SingleOrDefaultAsync(x => x.Id == projectId, ct);
        if (p is null) return Error.NotAvailable;
        var role = user.Role;
        var extras = role.SeesQuotePrices()
            ? await db.QuoteDecisions.Where(d => d.ProjectId == projectId && d.Outcome == DecisionOutcome.Approved).SumAsync(d => d.Quote.Total, ct) : (decimal?)null;
        return new ProjectDetailsResult(p.Id, p.Name, p.CustomerId, p.Customer.Name, p.StartDate, p.DueDate, p.AgreedScope, p.Currency,
            role.SeesPrices() ? p.HourlyRate : null,
            role.SeesPrices() || role.IsCustomer() ? p.AgreedPrice : null,
            !role.IsCustomer() || p.ShareHours ? p.PlannedHours : null,
            p.ShareHours, role.CanManageProjects(), extras);
    }

    public async Task<Result<Guid>> CreateAsync(SaveProjectCommand command, CancellationToken ct)
    {
        if (!user.Role.CanManageProjects()) return Error.NotAllowed;
        if (Check(command) is { } error) return error;

        return await db.InTransactionAsync<Guid>(async () =>
        {
            await db.LockOrganizationAsync(user.CurrentOrganizationId, ct);
            if (!await db.Customers.AnyAsync(c => c.Id == command.CustomerId, ct)) return Error.Invalid("Choose a customer from the list.");
            var project = new Project { Id = Guid.CreateVersion7(), OrganizationId = user.CurrentOrganizationId, CustomerId = command.CustomerId, Name = "" };
            Apply(project, command);
            if (await NameIsUsedAsync(project, ct)) return NameUsed;
            db.Projects.Add(project);
            if (!user.Role.SeesAllProjects())
                db.ProjectAccess.Add(new ProjectAccess
                {
                    OrganizationId = project.OrganizationId, ProjectId = project.Id, MembershipId = user.Membership.Id, AddedAt = clock.GetUtcNow(),
                });
            audit.Record("project.created", project.Id, project.Id, string.Join("; ", Terms(project).Select(t => $"{t.Name}: {t.Value}")));
            return project.Id;
        }, ct);
    }

    public async Task<Result<Done>> ChangeAsync(Guid projectId, SaveProjectCommand command, CancellationToken ct)
    {
        if (!await access.VisibleProjects().AnyAsync(p => p.Id == projectId, ct)) return Error.NotAvailable;
        if (!user.Role.CanManageProjects()) return Error.NotAllowed;
        if (Check(command) is { } error) return error;

        return await db.InTransactionAsync<Done>(async () =>
        {
            await db.LockOrganizationAsync(user.CurrentOrganizationId, ct);
            var project = await access.VisibleProjects().SingleOrDefaultAsync(p => p.Id == projectId, ct);
            if (project is null) return Error.NotAvailable;
            if (project.CustomerId != command.CustomerId) return Error.Invalid("A project cannot move to another customer.");
            // Totals of one project are added together, which only works in one currency.
            if (project.Currency != command.Currency && await db.Quotes.AnyAsync(q => q.Request.ProjectId == projectId, ct))
                return Error.Conflict("The currency cannot change after the first quote was sent.");
            var before = Terms(project);
            Apply(project, command);
            if (await NameIsUsedAsync(project, ct)) return NameUsed;
            audit.Record("project.changed", project.Id, project.Id, Changes(before, Terms(project)));
            return new Done();
        }, ct);
    }

    private static readonly Error NameUsed = Error.Conflict("You already have a project with this name for this customer.");

    /// <summary>Looks only at projects the person can open, so the answer never reveals a hidden one.</summary>
    private Task<bool> NameIsUsedAsync(Project project, CancellationToken ct)
    {
        var (id, customerId, lower) = (project.Id, project.CustomerId, project.Name.ToLowerInvariant());
        return access.VisibleProjects().AnyAsync(p => p.Id != id && p.CustomerId == customerId && p.ArchivedAt == null && p.Name.ToLower() == lower, ct);
    }

    private static void Apply(Project project, SaveProjectCommand command)
    {
        project.Name = command.Name!.Trim();
        project.AgreedScope = command.AgreedScope?.Trim() ?? "";
        project.Currency = command.Currency!;
        (project.StartDate, project.DueDate) = (command.StartDate, command.DueDate);
        (project.HourlyRate, project.AgreedPrice) = (command.HourlyRate, command.AgreedPrice);
        (project.PlannedHours, project.ShareHours) = (command.PlannedHours, command.ShareHours);
    }

    /// <summary>The agreed values that the history keeps. The name and scope text are left out because they can be long.</summary>
    private static (string Name, string Value)[] Terms(Project p) =>
    [
        ("currency", p.Currency),
        ("hourly rate", Text(p.HourlyRate)), ("agreed price", Text(p.AgreedPrice)), ("planned hours", Text(p.PlannedHours)),
        ("start", p.StartDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "none"), ("due", p.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "none"),
        ("hours shared", p.ShareHours ? "yes" : "no"),
    ];

    private static string Text(decimal? value) => value?.ToString("0.00", CultureInfo.InvariantCulture) ?? "none";

    private static string? Changes((string Name, string Value)[] before, (string Name, string Value)[] after)
    {
        var changes = before.Zip(after).Where(x => x.First.Value != x.Second.Value).Select(x => $"{x.First.Name}: {x.First.Value} to {x.Second.Value}").ToList();
        return changes.Count == 0 ? null : string.Join("; ", changes);
    }

    private static Error? Check(SaveProjectCommand command)
    {
        if ((command.Name?.Trim() ?? "").Length is 0 or > 200) return Error.Invalid("Enter a project name of up to 200 characters.");
        if (command.AgreedScope?.Trim().Length > 4000) return Error.Invalid("Keep the agreed scope under 4,000 characters.");
        if (command.Currency is null || !Money.Currencies.Contains(command.Currency)) return Error.Invalid("Choose a currency from the list.");
        if (!Money.IsAmount(command.HourlyRate)) return Error.Invalid("Enter an hourly rate with up to two decimals, such as 40.00.");
        if (command.AgreedPrice is { } price && !Money.IsAmount(price)) return Error.Invalid("Enter an agreed price with up to two decimals, such as 3200.00.");
        if (command.PlannedHours is { } hours && (!Money.IsAmount(hours) || hours > 100_000)) return Error.Invalid("Enter planned hours between 0 and 100,000.");
        return command.DueDate < command.StartDate ? Error.Invalid("The due date cannot be before the start date.") : null;
    }
}
