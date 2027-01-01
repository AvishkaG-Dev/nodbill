using Nodbill.Application.Common;

namespace Nodbill.Application.Features.Quotes;

/// <summary>The price for a request: written as a draft, then sent as a version that never changes.</summary>
public interface IQuoteService
{
    Task<Result<List<QuoteResult>>> ListAsync(Guid requestId, CancellationToken ct);
    Task<Result<QuoteDraftResult>> GetDraftAsync(Guid requestId, CancellationToken ct);
    Task<Result<Done>> SaveDraftAsync(SaveDraftCommand command, CancellationToken ct);
    Task<Result<Guid>> SendAsync(SendQuoteCommand command, CancellationToken ct);
}
