using Nodbill.Application.Common;

namespace Nodbill.Application.Features.Projects;

/// <summary>Projects the person may open.</summary>
public interface IProjectService
{
    Task<List<ProjectResult>> ListAsync(CancellationToken ct);

    /// <summary>A project the person may not open looks the same as one that does not exist.</summary>
    Task<Result<ProjectResult>> GetAsync(Guid projectId, CancellationToken ct);
}
