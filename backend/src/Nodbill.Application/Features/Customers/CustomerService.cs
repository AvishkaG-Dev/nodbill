using Microsoft.EntityFrameworkCore;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Common;
using Nodbill.Application.Features.Projects;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Customers;

public class CustomerService(IUserContext user, INodbillDb db) : ICustomerService
{
    public async Task<Result<List<CustomerResult>>> ListAsync(CancellationToken ct)
    {
        if (!user.Role.SeesAllProjects()) return Error.NotAllowed;
        return await db.Customers.OrderBy(c => c.Name)
            .Select(c => new CustomerResult(c.Id, c.Name, db.Projects.Where(p => p.CustomerId == c.Id && p.ArchivedAt == null)
                .OrderBy(p => p.Name).Select(p => new ProjectRef(p.Id, p.Name)).ToList())).ToListAsync(ct);
    }
}
