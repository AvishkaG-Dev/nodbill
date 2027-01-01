using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Projects;

/// <summary>Just enough of a project to name it and link to it.</summary>
public record ProjectRef(Guid Id, string Name);
public record ProjectResult(Guid Id, string Name, string CustomerName, DateOnly? DueDate);

/// <summary>Money and hours are empty when the person may not see them.</summary>
public record ProjectDetailsResult(
    Guid Id, string Name, Guid CustomerId, string CustomerName, DateOnly? StartDate, DateOnly? DueDate, string AgreedScope,
    string Currency, decimal? HourlyRate, decimal? AgreedPrice, decimal? PlannedHours, bool ShareHours, bool CanChange, decimal? ApprovedExtras);

public record SaveProjectCommand(
    Guid CustomerId, string? Name, DateOnly? StartDate, DateOnly? DueDate, string? AgreedScope,
    string? Currency, decimal HourlyRate, decimal? AgreedPrice, decimal? PlannedHours, bool ShareHours);

public record ProjectPersonResult(Guid MembershipId, string Name, Role Role, bool SeesAllProjects, bool CanRemove);
public record ProjectPeopleResult(List<ProjectPersonResult> People, bool CanAdd);
public record CandidateResult(Guid MembershipId, string Name, Role Role);
public record GrantAccessCommand(Guid ProjectId, IReadOnlyCollection<Guid> MembershipIds);
