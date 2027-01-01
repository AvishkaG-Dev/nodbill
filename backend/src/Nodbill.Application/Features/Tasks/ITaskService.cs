using Nodbill.Application.Common;
using Nodbill.Domain.Projects;

namespace Nodbill.Application.Features.Tasks;

/// <summary>Work that is part of the agreed price of a project.</summary>
public interface ITaskService
{
    Task<List<TaskResult>> ListAsync(Guid? projectId, CancellationToken ct);
    Task<Result<Guid>> AddAsync(Guid projectId, SaveTaskCommand command, CancellationToken ct);
    Task<Result<Done>> ChangeAsync(Guid taskId, SaveTaskCommand command, CancellationToken ct);
    Task<Result<Done>> MoveAsync(Guid taskId, TaskState status, CancellationToken ct);
    /// <summary>Only for a task without hours, so that no work disappears.</summary>
    Task<Result<Done>> RemoveAsync(Guid taskId, CancellationToken ct);
}
