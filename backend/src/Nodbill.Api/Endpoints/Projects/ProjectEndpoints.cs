using Nodbill.Api.ErrorHandling;
using Nodbill.Application.Features.Projects.GrantAccess;
using Nodbill.Application.Features.Projects.ProjectPeople;
using Nodbill.Application.Features.Projects.RevokeAccess;
using Nodbill.Application.Features.Projects.ViewProjects;
using Nodbill.Contracts.Projects;

namespace Nodbill.Api.Endpoints.Projects;

internal static class ProjectEndpoints
{
    public static void MapProjects(this RouteGroupBuilder organization)
    {
        var projects = organization.MapGroup("/projects");

        projects.MapGet("", async (ViewProjectsHandler handler, CancellationToken ct) => (await handler.ListAsync(ct)).Select(p => p.ToContract()));

        projects.MapGet("/{projectId:guid}", async (Guid projectId, ViewProjectsHandler handler, CancellationToken ct) =>
            (await handler.GetAsync(projectId, ct)).ToOk(p => p.ToContract()));

        projects.MapGet("/{projectId:guid}/people", async (Guid projectId, ProjectPeopleHandler handler, CancellationToken ct) =>
            (await handler.ListAsync(projectId, ct)).ToOk(r => new ProjectPeopleResponse(
                [.. r.People.Select(p => new ProjectPersonResponse(p.MembershipId, p.Name, p.Role.ToContract(), p.SeesAllProjects, p.CanRemove))], r.CanAdd)));

        projects.MapGet("/{projectId:guid}/candidates", async (Guid projectId, ProjectPeopleHandler handler, CancellationToken ct) =>
            (await handler.CandidatesAsync(projectId, ct)).ToOk(r => r.Select(c => new CandidateResponse(c.MembershipId, c.Name, c.Role.ToContract()))));

        projects.MapPost("/{projectId:guid}/people", async (Guid projectId, GrantAccessRequest body, GrantAccessHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(new GrantAccessCommand(projectId, [.. body.MembershipIds ?? []]), ct)).ToNoContent());

        projects.MapDelete("/{projectId:guid}/people/{membershipId:guid}", async (Guid projectId, Guid membershipId, RevokeAccessHandler handler, CancellationToken ct) =>
            (await handler.HandleAsync(projectId, membershipId, ct)).ToNoContent());
    }
}
