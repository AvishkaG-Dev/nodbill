using Microsoft.AspNetCore.Authorization;
using Nodbill.Application.Authorization;

namespace Nodbill.Api.Middleware;

public static class UserContextMiddleware
{
    /// <summary>Fills IUserContext for every signed-in request. Call after UseAuthorization, which has checked the token by then.</summary>
    public static void UseUserContext(this IApplicationBuilder app) => app.Use(async (http, next) =>
    {
        var endpoint = http.GetEndpoint();
        if (endpoint is not null && endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null)
            await http.RequestServices.GetRequiredService<UserDirectory>().SignInAsync(http.RequestAborted);
        await next(http);
    });
}
