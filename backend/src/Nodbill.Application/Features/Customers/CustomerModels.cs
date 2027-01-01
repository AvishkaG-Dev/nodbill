using Nodbill.Application.Features.Projects;

namespace Nodbill.Application.Features.Customers;

public record CustomerResult(Guid Id, string Name, List<ProjectRef> Projects);
