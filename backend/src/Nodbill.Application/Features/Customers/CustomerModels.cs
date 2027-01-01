using Nodbill.Application.Features.Projects;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Customers;

public record CustomerResult(Guid Id, string Name, string? ContactName, string? ContactEmail, List<ProjectRef> Projects);
public record CustomerPersonResult(Guid MembershipId, string Name, string? Email, Role Role, List<ProjectRef> Projects);
public record CustomerDetailsResult(Guid Id, string Name, string? ContactName, string? ContactEmail, List<ProjectResult> Projects, List<CustomerPersonResult> People);
public record SaveCustomerCommand(string? Name, string? ContactName, string? ContactEmail);
