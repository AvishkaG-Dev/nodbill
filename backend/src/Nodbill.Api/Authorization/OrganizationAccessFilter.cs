using Nodbill.Api.ErrorHandling;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;

namespace Nodbill.Api.Authorization;

/// <summary>Runs before every agency endpoint.</summary>
internal class OrganizationAccessFilter(OrganizationAuthorizer organizations) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var organizationId = Guid.Parse((string)http.Request.RouteValues["orgId"]!);
        return await organizations.OpenAsync(organizationId, http.RequestAborted) ? await next(context) : Error.NotAvailable.ToProblem();
    }
}
