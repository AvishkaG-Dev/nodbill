using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Nodbill.Api.ErrorHandling;
using Nodbill.Application.Features.Organizations.AcceptInvitation;
using Nodbill.Application.Features.Organizations.CancelInvitation;
using Nodbill.Application.Features.Organizations.MyInvitations;
using Nodbill.Application.Features.Organizations.SendInvitation;
using Nodbill.Application.Features.Organizations.ViewPeople;
using Nodbill.Contracts.Organizations;

namespace Nodbill.Api.Endpoints.Organizations;

internal static class InvitationEndpoints
{
    internal const string RateLimit = "invitations";

    public static void AddInvitationRateLimit(this RateLimiterOptions options, int perMinute) => options.AddPolicy(RateLimit, http =>
        RateLimitPartition.GetFixedWindowLimiter(http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = perMinute, Window = TimeSpan.FromMinutes(1) }));

    public static void MapInvitations(this RouteGroupBuilder organization)
    {
        var invitations = organization.MapGroup("/invitations");
        invitations.MapGet("", async (ViewPeopleHandler handler, CancellationToken ct) =>
            (await handler.InvitationsAsync(ct)).ToOk(r => r.Select(i => i.ToContract())));

        invitations.MapPost("", async (SendInvitationRequest body, SendInvitationHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new SendInvitationCommand(body.Email ?? "", body.Role.ToDomain(), body.CustomerId, [.. body.ProjectIds ?? []]), ct);
            return result.Error?.ToProblem() ?? Results.Created((string?)null, result.Value!.ToContract());
        }).Produces<InvitationResponse>(StatusCodes.Status201Created);

        invitations.MapDelete("/{invitationId:guid}", async (Guid invitationId, CancelInvitationHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(invitationId, ct)).ToNoContent());
    }

    /// <summary>Outside the agency group, because the person does not belong to the agency yet.</summary>
    public static void MapInvitationLinks(this IEndpointRouteBuilder app)
    {
        var links = app.MapGroup("/api/v1/invitations").RequireRateLimiting(RateLimit);
        links.MapPost("/preview", async (InvitationTokenRequest body, PreviewInvitationHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(body.Token, ct)).ToOk(p => new InvitationPreviewResponse(p.AgencyName, p.InvitedBy, p.Email, p.Role.ToContract(), p.CustomerName, p.ExpiresAt)))
            .AllowAnonymous();
        links.MapPost("/accept", async (InvitationTokenRequest body, AcceptInvitationHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(body.Token, ct)).ToOk(id => new AcceptInvitationResponse(id)));

        var mine = app.MapGroup("/api/v1/me/invitations");
        mine.MapGet("", async (MyInvitationsHandler handler, CancellationToken ct) => (await handler.HandleAsync(ct))
            .Select(i => new MyInvitationResponse(i.Id, i.OrganizationName, i.InvitedBy, i.Role.ToContract(), i.CustomerName, i.ExpiresAt)));
        mine.MapPost("/{invitationId:guid}/accept", async (Guid invitationId, AcceptInvitationHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(invitationId, ct)).ToOk(id => new AcceptInvitationResponse(id)));
    }
}
