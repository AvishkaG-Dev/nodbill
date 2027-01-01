using Nodbill.Application.Common;

namespace Nodbill.Application.Features.Projects;

/// <summary>Who may open one project.</summary>
public interface IProjectPeopleService
{
    Task<Result<ProjectPeopleResult>> ListAsync(Guid projectId, CancellationToken ct);

    /// <summary>People who could be added.</summary>
    Task<Result<List<CandidateResult>>> ListCandidatesAsync(Guid projectId, CancellationToken ct);

    /// <summary>Safe to repeat.</summary>
    Task<Result<Done>> AddAsync(GrantAccessCommand command, CancellationToken ct);

    /// <summary>Safe to repeat.</summary>
    Task<Result<Done>> RemoveAsync(Guid projectId, Guid membershipId, CancellationToken ct);
}
