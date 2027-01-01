using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Projects;

/// <summary>Just enough of a project to name it and link to it.</summary>
public record ProjectRef(Guid Id, string Name);
public record ProjectResult(Guid Id, string Name, string CustomerName, DateOnly? DueDate);

public record ProjectPersonResult(Guid MembershipId, string Name, Role Role, bool SeesAllProjects, bool CanRemove);
public record ProjectPeopleResult(List<ProjectPersonResult> People, bool CanAdd);
public record CandidateResult(Guid MembershipId, string Name, Role Role);
public record GrantAccessCommand(Guid ProjectId, IReadOnlyCollection<Guid> MembershipIds);
