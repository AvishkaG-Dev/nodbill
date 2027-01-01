using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Nodbill.Api.ErrorHandling;
using Nodbill.Api.Middleware;
using Nodbill.Application.Features.Organizations;
using Nodbill.Contracts.Organizations;

namespace Nodbill.Api.Controllers;

[Route("api/v1/orgs")]
[Tags("Organizations")]
public sealed class OrganizationsController(IOrganizationService organizations) : NodbillController
{
    [HttpPost]
    [EnableRateLimiting(RateLimits.Invitations)]
    [EndpointSummary("Create an organization and become its owner. One per person, safe to repeat")]
    [ProducesResponseType<CreateOrganizationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CreateOrganizationResponse>> Create(CreateOrganizationRequest body, CancellationToken ct)
    {
        var result = await organizations.CreateAsync(body.Name, ct);
        return result.ToOk(id => new CreateOrganizationResponse(id));
    }

    [HttpGet("{orgId:guid}")]
    [EndpointSummary("One organization, as the person sees it")]
    [ProducesResponseType<OrganizationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrganizationResponse>> Get(CancellationToken ct)
    {
        var result = await organizations.GetAsync(ct);
        return result.ToContract();
    }
}
