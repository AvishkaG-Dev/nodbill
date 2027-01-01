using Nodbill.Application.Features.Organizations.ViewPeople;
using Nodbill.Application.Features.Projects.ViewProjects;
using Nodbill.Contracts.Common;
using Nodbill.Contracts.Organizations;
using Nodbill.Contracts.Projects;
using Nodbill.Domain.Organizations;

namespace Nodbill.Api.Endpoints;

/// <summary>Names must match on both sides. A unit test checks that they do.</summary>
public static class Mapping
{
    public static UserRole ToContract(this Role role) => Enum.Parse<UserRole>(role.ToString());
    public static Role ToDomain(this UserRole role) => Enum.Parse<Role>(role.ToString());

    internal static ProjectResponse ToContract(this ProjectResult p) => new(p.Id, p.Name, p.CustomerName, p.DueDate);
    internal static IReadOnlyList<ProjectRefResponse> ToContract(this List<ProjectRef> projects) => [.. projects.Select(p => new ProjectRefResponse(p.Id, p.Name))];
    internal static InvitationResponse ToContract(this InvitationResult i) => new(i.Id, i.Email, i.Role.ToContract(), i.CustomerName, i.ExpiresAt);
}
