using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Projects.ViewProjects;

public record WorkspaceResult(Guid Id, string Name, Role Role, string? CustomerName, int ProjectCount);
public record ProjectResult(Guid Id, string Name, string CustomerName, DateOnly? DueDate);

public class ViewProjectsHandler(ProjectAuthorizer access)
{
    public async Task<WorkspaceResult> WorkspaceAsync(CancellationToken ct) => new(access.OrganizationId, access.Me.Organization.Name,
        access.Me.Role, access.Me.Customer?.Name, await access.VisibleProjects().CountAsync(p => p.ArchivedAt == null, ct));

    public Task<List<ProjectResult>> ListAsync(CancellationToken ct) => access.VisibleProjects().Where(p => p.ArchivedAt == null)
        .OrderBy(p => p.DueDate).ThenBy(p => p.Name).Select(p => new ProjectResult(p.Id, p.Name, p.Customer.Name, p.DueDate)).ToListAsync(ct);

    public async Task<Result<ProjectResult>> GetAsync(Guid projectId, CancellationToken ct) =>
        await access.VisibleProjects().Where(p => p.Id == projectId)
            .Select(p => new ProjectResult(p.Id, p.Name, p.Customer.Name, p.DueDate)).SingleOrDefaultAsync(ct) is { } project
            ? project : Error.NotAvailable;
}
