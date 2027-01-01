using Nodbill.Application.Common;

namespace Nodbill.Application.Features.Requests;

/// <summary>Extra work that customers ask for, and its files.</summary>
public interface IRequestService
{
    Task<List<RequestResult>> ListAsync(Guid? projectId, CancellationToken ct);
    Task<Result<RequestDetailsResult>> GetAsync(Guid requestId, CancellationToken ct);
    Task<Result<Guid>> SubmitAsync(SubmitRequestCommand command, CancellationToken ct);
    Task<Result<Guid>> AddFileAsync(AddFileCommand command, CancellationToken ct);
    Task<Result<FileContent>> OpenFileAsync(Guid requestId, Guid fileId, CancellationToken ct);
}
