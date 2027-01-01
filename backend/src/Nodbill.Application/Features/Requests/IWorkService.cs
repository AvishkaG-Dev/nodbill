using Nodbill.Application.Common;

namespace Nodbill.Application.Features.Requests;

/// <summary>The steps of approved extra work. Asking for a step that was already taken changes nothing.</summary>
public interface IWorkService
{
    Task<Result<Done>> StartAsync(Guid requestId, CancellationToken ct);
    Task<Result<Done>> CompleteAsync(Guid requestId, CancellationToken ct);
    /// <summary>For work that was marked as done by mistake. Only managers, and only before it is invoiced.</summary>
    Task<Result<Done>> ReopenAsync(Guid requestId, CancellationToken ct);
}
