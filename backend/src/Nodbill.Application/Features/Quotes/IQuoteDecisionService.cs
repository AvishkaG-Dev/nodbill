using Nodbill.Application.Common;

namespace Nodbill.Application.Features.Quotes;

/// <summary>The customer's answer to a quote, and the receipt of an approval.</summary>
public interface IQuoteDecisionService
{
    /// <summary>Deciding the same again returns the first decision.</summary>
    Task<Result<DecisionResult>> DecideAsync(DecideCommand command, CancellationToken ct);
    Task<Result<ReceiptFile>> GetReceiptAsync(Guid requestId, CancellationToken ct);
}
