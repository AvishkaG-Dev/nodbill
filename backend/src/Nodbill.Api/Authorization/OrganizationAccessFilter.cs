using Microsoft.AspNetCore.Mvc.Filters;
using Nodbill.Api.ErrorHandling;
using Nodbill.Application.Authorization;
using Nodbill.Application.Common;

namespace Nodbill.Api.Authorization;

/// <summary>
/// Runs for every controller. When the address has an {orgId}, the person must belong to that organization, and it becomes the open one.
/// Without an {orgId} no organization is open, so the global filter returns no organization data.
/// </summary>
internal sealed class OrganizationAccessFilter : IAsyncAuthorizationFilter
{
    public const string RouteKey = "orgId";

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;
        if (!http.Request.RouteValues.TryGetValue(RouteKey, out var value)) return;
        var organizations = http.RequestServices.GetRequiredService<OrganizationAuthorizer>();
        if (!Guid.TryParse(value?.ToString(), out var organizationId) || !await organizations.OpenAsync(organizationId, http.RequestAborted))
            context.Result = Error.NotAvailable.ToProblem();
    }
}
