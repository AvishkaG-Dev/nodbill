using Nodbill.Contracts.Projects;

namespace Nodbill.Contracts.Customers;

public record CustomerResponse(Guid Id, string Name, IReadOnlyList<ProjectRefResponse> Projects);
