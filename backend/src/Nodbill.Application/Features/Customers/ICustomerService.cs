using Nodbill.Application.Common;

namespace Nodbill.Application.Features.Customers;

/// <summary>The organization's customers. Owners, admins and managers. Managers get only the projects they can open.</summary>
public interface ICustomerService
{
    Task<Result<List<CustomerResult>>> ListAsync(CancellationToken ct);

    /// <summary>One customer, with its projects and the people who joined.</summary>
    Task<Result<CustomerDetailsResult>> GetAsync(Guid customerId, CancellationToken ct);

    /// <summary>Returns the new customer's ID. A name can be used once in each organization.</summary>
    Task<Result<Guid>> AddAsync(SaveCustomerCommand command, CancellationToken ct);

    Task<Result<Done>> ChangeAsync(Guid customerId, SaveCustomerCommand command, CancellationToken ct);
}
