using Microsoft.AspNetCore.Mvc;
using Nodbill.Api.ErrorHandling;
using Nodbill.Application.Features.Customers;
using Nodbill.Contracts.Customers;

namespace Nodbill.Api.Controllers;

[Route("api/v1/orgs/{orgId:guid}/customers")]
[Tags("Customers")]
public sealed class CustomersController(ICustomerService customers) : NodbillController
{
    [HttpGet]
    [EndpointSummary("Customers and their projects. Owners and admins")]
    [ProducesResponseType<List<CustomerResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<CustomerResponse>>> List(CancellationToken ct)
    {
        var result = await customers.ListAsync(ct);
        return result.ToOk(r => r.ToContract());
    }
}
