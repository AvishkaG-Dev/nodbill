using Nodbill.Domain.Quotes;

namespace Nodbill.Application.Abstractions.Documents;

public record Receipt(string OrganizationName, string CustomerName, string ProjectName, Quote Quote, QuoteDecision Decision, string DecidedBy);

/// <summary>Draws the PDF of an approval. The same approval always gives the same content.</summary>
public interface IReceiptRenderer
{
    byte[] Render(Receipt receipt);
}
