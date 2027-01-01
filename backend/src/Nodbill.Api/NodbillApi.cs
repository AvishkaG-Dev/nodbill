using System.Text.Json;
using System.Text.Json.Serialization;
using Nodbill.Api.Authentication;
using Nodbill.Api.Authorization;
using Nodbill.Api.Endpoints.Me;
using Nodbill.Api.Endpoints.Organizations;
using Nodbill.Api.Endpoints.Projects;
using Nodbill.Api.Middleware;
using Nodbill.Application;
using Nodbill.Application.Abstractions.Identity;
using Nodbill.Infrastructure;
using Nodbill.Infrastructure.Persistence;

namespace Nodbill.Api;

/// <summary>Everything except sign-in, which the host adds. The product uses Entra; the test host in tests/ uses test people.</summary>
public static class NodbillApi
{
    public static void AddNodbill(this WebApplicationBuilder builder)
    {
        builder.Services.AddApplication();
        builder.Services.AddInfrastructure(builder.Environment.IsDevelopment() ? Path.GetFullPath("../../../.local/mail", builder.Environment.ContentRootPath) : null);
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ICurrentActor, CurrentActor>();
        builder.Services.AddProblemDetails();
        builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false)));
        builder.Services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.AddInvitationRateLimit(builder.Configuration.GetValue("RateLimits:InvitationsPerMinute", 20));
        });
    }

    public static void UseNodbill(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UsePrivateResponses();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();

        app.MapGet("/health/live", () => new { status = "ok" }).AllowAnonymous();
        app.MapGet("/health/ready", async (NodbillDbContext db, CancellationToken ct) =>
            await db.Database.CanConnectAsync(ct) ? Results.Ok(new { status = "ok" }) : Results.StatusCode(503)).AllowAnonymous();
        app.MapMe();
        app.MapInvitationLinks();
        app.MapCreateOrganization();
        var organization = app.MapGroup("/api/v1/orgs/{orgId:guid}").AddEndpointFilter<OrganizationAccessFilter>();
        organization.MapOrganization();
        organization.MapProjects();
        organization.MapInvitations();
    }
}

/// <summary>Lets the integration tests start this exact program.</summary>
public sealed class ProductMarker;
