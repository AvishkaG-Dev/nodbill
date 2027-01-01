using Nodbill.Application.Common;

namespace Nodbill.Application.Features.Projects;

/// <summary>Projects the person may open.</summary>
public interface IProjectService
{
    Task<List<ProjectResult>> ListAsync(CancellationToken ct);

    /// <summary>A project the person may not open looks the same as one that does not exist.</summary>
    Task<Result<ProjectDetailsResult>> GetAsync(Guid projectId, CancellationToken ct);

    /// <summary>Owners, admins and managers. A manager is added to the new project. Returns its ID.</summary>
    Task<Result<Guid>> CreateAsync(SaveProjectCommand command, CancellationToken ct);

    /// <summary>The customer cannot change, because its people may already have access.</summary>
    Task<Result<Done>> ChangeAsync(Guid projectId, SaveProjectCommand command, CancellationToken ct);
}
