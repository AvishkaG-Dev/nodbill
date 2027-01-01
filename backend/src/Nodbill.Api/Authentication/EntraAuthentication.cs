using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Identity.Web;
using Nodbill.Api.Authorization;
using Nodbill.Contracts.Users;

namespace Nodbill.Api.Authentication;

public static class EntraAuthentication
{
    public static void AddEntraAuthentication(this WebApplicationBuilder builder)
    {
        var entra = builder.Configuration.GetSection("AzureAd");
        // These checks also refuse the placeholders in appsettings.json.
        if (!Guid.TryParse(entra["TenantId"], out var tenantId) || !Guid.TryParse(entra["ClientId"], out _)
            || !Uri.TryCreate(entra["Instance"], UriKind.Absolute, out _) || !Guid.TryParse(builder.Configuration["Spa:ClientId"], out _))
            throw new InvalidOperationException("Microsoft Entra is not set up. See docs/entra-setup.md.");

        // Checks signature, issuer, audience and lifetime.
        builder.Services.AddMicrosoftIdentityWebApiAuthentication(builder.Configuration);
        builder.Services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, o => o.MapInboundClaims = false);
        builder.Services.AddAccessPolicy(tenantId);
        builder.Services.AddSingleton(new SignInConfigResponse("entra", builder.Configuration["Spa:ClientId"],
            $"{entra["Instance"]!.TrimEnd('/')}/{tenantId}", $"api://{entra["ClientId"]}/{AccessPolicy.Scope}"));
    }
}
