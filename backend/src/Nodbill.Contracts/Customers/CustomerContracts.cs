using Nodbill.Contracts.Common;
using Nodbill.Contracts.Projects;

namespace Nodbill.Contracts.Customers;

public record CustomerResponse(Guid Id, string Name, string? ContactName, string? ContactEmail, IReadOnlyList<ProjectRefResponse> Projects);
public record CustomerPersonResponse(Guid MembershipId, string Name, string? Email, UserRole Role, IReadOnlyList<ProjectRefResponse> Projects);
public record CustomerDetailsResponse(Guid Id, string Name, string? ContactName, string? ContactEmail, IReadOnlyList<ProjectResponse> Projects, IReadOnlyList<CustomerPersonResponse> People);
public record SaveCustomerRequest(string? Name, string? ContactName, string? ContactEmail);
