using Microsoft.AspNetCore.Authorization;

namespace Nodbill.Api.Authorization;

public static class AccessPolicy
{
    public const string Scope = "access_as_user";

    /// <summary>Applies to every endpoint unless it says AllowAnonymous. Needs the right directory, a person and the API's scope.</summary>
    public static void AddAccessPolicy(this IServiceCollection services, Guid tenantId)
    {
        var policy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().RequireAssertion(context =>
            Guid.TryParse(context.User.FindFirst("tid")?.Value, out var tenant) && tenant == tenantId
            && Guid.TryParse(context.User.FindFirst("oid")?.Value, out _)
            && (context.User.FindFirst("scp")?.Value.Split(' ').Contains(Scope) ?? false)).Build();
        services.AddAuthorizationBuilder().SetFallbackPolicy(policy).SetDefaultPolicy(policy);
    }
}
