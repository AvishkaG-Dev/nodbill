using Nodbill.Contracts.Common;

namespace Nodbill.Contracts.Projects;

public record ProjectResponse(Guid Id, string Name, string CustomerName, DateOnly? DueDate);
public record ProjectDetailsResponse(
    Guid Id, string Name, Guid CustomerId, string CustomerName, DateOnly? StartDate, DateOnly? DueDate, string AgreedScope,
    string Currency, decimal? HourlyRate, decimal? AgreedPrice, decimal? PlannedHours, bool ShareHours, bool CanChange, decimal? ApprovedExtras);
public record SaveProjectRequest(
    Guid CustomerId, string? Name, DateOnly? StartDate, DateOnly? DueDate, string? AgreedScope,
    string? Currency, decimal HourlyRate, decimal? AgreedPrice, decimal? PlannedHours, bool ShareHours);
public record ProjectRefResponse(Guid Id, string Name);
public record ProjectPersonResponse(Guid MembershipId, string Name, UserRole Role, bool SeesAllProjects, bool CanRemove);
public record ProjectPeopleResponse(IReadOnlyList<ProjectPersonResponse> People, bool CanAdd);
public record CandidateResponse(Guid MembershipId, string Name, UserRole Role);
public record GrantAccessRequest(IReadOnlyList<Guid>? MembershipIds);
