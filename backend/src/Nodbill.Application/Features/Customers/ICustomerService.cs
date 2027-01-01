using Nodbill.Application.Common;

namespace Nodbill.Application.Features.Customers;

/// <summary>The organization's customers. Owners and admins only.</summary>
public interface ICustomerService
{
    /// <summary>Customers and their projects.</summary>
    Task<Result<List<CustomerResult>>> ListAsync(CancellationToken ct);
}
