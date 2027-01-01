using Nodbill.Application.Common;

namespace Nodbill.Application.Features.Time;

/// <summary>Hours that people write down, and what is left of the agreed hours.</summary>
public interface ITimeService
{
    Task<Result<ProjectTimeResult>> GetProjectAsync(Guid projectId, CancellationToken ct);
    /// <summary>Projects with agreed hours, the fullest first.</summary>
    Task<Result<List<ProjectBudgetResult>>> ListProjectsAsync(CancellationToken ct);
    Task<Result<List<TimeEntryResult>>> ListEntriesAsync(Guid? projectId, bool onlyMine, CancellationToken ct);
    Task<Result<Guid>> AddAsync(AddTimeCommand command, CancellationToken ct);
    Task<Result<Done>> RemoveAsync(Guid entryId, CancellationToken ct);
}
