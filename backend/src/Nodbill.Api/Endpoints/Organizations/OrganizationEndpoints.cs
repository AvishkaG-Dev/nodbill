using Nodbill.Api.ErrorHandling;
using Nodbill.Application.Features.Organizations.ChangeRole;
using Nodbill.Application.Features.Organizations.CreateOrganization;
using Nodbill.Application.Features.Organizations.RemovePerson;
using Nodbill.Application.Features.Organizations.ViewPeople;
using Nodbill.Application.Features.Projects.ViewProjects;
using Nodbill.Contracts.Customers;
using Nodbill.Contracts.Organizations;

namespace Nodbill.Api.Endpoints.Organizations;

internal static class OrganizationEndpoints
{
    /// <summary>Outside the organization group, because the organization does not exist yet.</summary>
    public static void MapCreateOrganization(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/v1/orgs", async (CreateOrganizationRequest body, CreateOrganizationHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(body.Name, ct)).ToOk(id => new CreateOrganizationResponse(id))).RequireRateLimiting(InvitationEndpoints.RateLimit);

    public static void MapOrganization(this RouteGroupBuilder organization)
    {
        organization.MapGet("", async (ViewProjectsHandler handler, CancellationToken ct) =>
        {
            var w = await handler.WorkspaceAsync(ct);
            return new OrganizationResponse(w.Id, w.Name, w.Role.ToContract(), w.CustomerName, w.ProjectCount);
        });

        organization.MapGet("/people", async (ViewPeopleHandler handler, CancellationToken ct) => (await handler.PeopleAsync(ct)).ToOk(r => r.Select(p =>
            new PersonResponse(p.MembershipId, p.Name, p.Email, p.Role.ToContract(), p.CustomerName, p.Projects.ToContract(), p.CanChange))));

        organization.MapGet("/customers", async (ViewPeopleHandler handler, CancellationToken ct) =>
            (await handler.CustomersAsync(ct)).ToOk(r => r.Select(c => new CustomerResponse(c.Id, c.Name, c.Projects.ToContract()))));

        organization.MapPatch("/people/{membershipId:guid}", async (Guid membershipId, ChangeRoleRequest body, ChangeRoleHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(membershipId, body.Role.ToDomain(), ct)).ToNoContent());

        organization.MapDelete("/people/{membershipId:guid}", async (Guid membershipId, RemovePersonHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(membershipId, ct)).ToNoContent());
    }
}
