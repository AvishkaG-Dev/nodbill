using Nodbill.Application.Features.Users.GetMe;
using Nodbill.Contracts.Users;

namespace Nodbill.Api.Endpoints.Me;

internal static class MeEndpoints
{
    public static void MapMe(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/me", async (GetMeHandler handler, CancellationToken ct) =>
        {
            var me = await handler.HandleAsync(ct);
            return new MeResponse(me.Id, me.Name, me.Email, [.. me.Agencies.Select(a => new MyOrganization(a.Id, a.Name, a.Role.ToContract()))]);
        });
        app.MapGet("/api/v1/sign-in-config", (SignInConfigResponse config) => config).AllowAnonymous();
    }
}
