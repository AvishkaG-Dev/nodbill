using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;

namespace Nodbill.Application.Features.Projects;

public class ProjectService(ProjectAuthorizer access) : IProjectService
{
    public Task<List<ProjectResult>> ListAsync(CancellationToken ct) => access.VisibleProjects().Where(p => p.ArchivedAt == null)
        .OrderBy(p => p.DueDate).ThenBy(p => p.Name).Select(p => new ProjectResult(p.Id, p.Name, p.Customer.Name, p.DueDate)).ToListAsync(ct);

    public async Task<Result<ProjectResult>> GetAsync(Guid projectId, CancellationToken ct) =>
        await access.VisibleProjects().Where(p => p.Id == projectId)
            .Select(p => new ProjectResult(p.Id, p.Name, p.Customer.Name, p.DueDate)).SingleOrDefaultAsync(ct) is { } project
            ? project : Error.NotAvailable;
}
