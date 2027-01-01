using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Formatters;
using Nodbill.Api.Authentication;
using Nodbill.Api.Authorization;
using Nodbill.Api.BackgroundJobs;
using Nodbill.Api.ErrorHandling;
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
        builder.Services.AddInfrastructure(builder.Environment.IsDevelopment() ? Path.GetFullPath("../../../.local", builder.Environment.ContentRootPath) : null);
        // Tests turn it off and send waiting emails themselves.
        if (builder.Configuration.GetValue("Outbox:Enabled", true)) builder.Services.AddHostedService<OutboxWorker>();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ICurrentActor, CurrentActor>();
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
        builder.Services.AddControllers(o =>
        {
            // Every controller, so nobody has to remember it.
            o.Filters.Add(new OrganizationAccessFilter());
            // JSON only.
            o.OutputFormatters.RemoveType<StringOutputFormatter>();
            foreach (var json in o.OutputFormatters.OfType<SystemTextJsonOutputFormatter>()) json.SupportedMediaTypes.Remove("text/json");
            foreach (var json in o.InputFormatters.OfType<SystemTextJsonInputFormatter>()) json.SupportedMediaTypes.Remove("text/json");
        }).AddApplicationPart(typeof(NodbillApi).Assembly).AddJsonOptions(o => AddEnumNames(o.JsonSerializerOptions));
        // OpenAPI reads these options, so Swagger shows the same names.
        builder.Services.ConfigureHttpJsonOptions(o => AddEnumNames(o.SerializerOptions));
        builder.Services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.AddInvitationRateLimit(builder.Configuration.GetValue("RateLimits:InvitationsPerMinute", 20));
        });
    }

    /// <summary>Controllers and health checks. Call last, after sign-in and permissions.</summary>
    public static void MapNodbill(this WebApplication app)
    {
        app.MapControllers();
        app.MapGet("/health/live", () => new { status = "ok" }).AllowAnonymous().WithTags("Health");
        app.MapGet("/health/ready", async (NodbillDbContext db, CancellationToken ct) =>
            await db.Database.CanConnectAsync(ct) ? Results.Ok(new { status = "ok" }) : Results.StatusCode(503)).AllowAnonymous().WithTags("Health");
    }

    private static void AddEnumNames(JsonSerializerOptions options) =>
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
}

/// <summary>Lets the integration tests start this exact program.</summary>
public sealed class ProductMarker;
