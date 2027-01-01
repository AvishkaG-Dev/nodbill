using Microsoft.Extensions.DependencyInjection;
using Nodbill.Application.Abstractions.Persistence;
using Nodbill.Application.Authorization;

namespace Nodbill.Application;

public static class DependencyInjection
{
    public static void AddApplication(this IServiceCollection services)
    {
        services.AddScoped<AccessScope>();
        services.AddScoped<UserDirectory>();
        services.AddScoped<OrganizationAuthorizer>();
        services.AddScoped<ProjectAuthorizer>();
        // Every use case class ends in "Handler".
        foreach (var handler in typeof(DependencyInjection).Assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false, IsNested: false } && t.Name.EndsWith("Handler", StringComparison.Ordinal)))
            services.AddScoped(handler);
    }
}
