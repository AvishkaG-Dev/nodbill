using Microsoft.AspNetCore.Mvc;
using Nodbill.Api.ErrorHandling;
using Nodbill.Application.Features.Customers;
using Nodbill.Contracts.Common;
using Nodbill.Contracts.Customers;

namespace Nodbill.Api.Controllers;

[Route("api/v1/orgs/{orgId:guid}/customers")]
[Tags("Customers")]
public sealed class CustomersController(ICustomerService customers) : NodbillController
{
    [HttpGet]
    [EndpointSummary("Customers and their projects. Owners, admins and managers")]
    [ProducesResponseType<List<CustomerResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<CustomerResponse>>> List(CancellationToken ct)
    {
        var result = await customers.ListAsync(ct);
        return result.ToOk(r => r.ToContract());
    }

    [HttpGet("{customerId:guid}")]
    [EndpointSummary("One customer with its projects and people")]
    [ProducesResponseType<CustomerDetailsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerDetailsResponse>> Get(Guid customerId, CancellationToken ct)
    {
        var result = await customers.GetAsync(customerId, ct);
        return result.ToOk(r => r.ToContract());
    }

    [HttpPost]
    [EndpointSummary("Add a customer")]
    [ProducesResponseType<CreatedResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CreatedResponse>> Add(SaveCustomerRequest body, CancellationToken ct)
    {
        var result = await customers.AddAsync(body.ToCommand(), ct);
        return result.ToCreated(id => new CreatedResponse(id));
    }

    [HttpPut("{customerId:guid}")]
    [EndpointSummary("Change a customer")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Change(Guid customerId, SaveCustomerRequest body, CancellationToken ct)
    {
        var result = await customers.ChangeAsync(customerId, body.ToCommand(), ct);
        return result.ToNoContent();
    }
}
