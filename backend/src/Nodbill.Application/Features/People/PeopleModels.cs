using Nodbill.Application.Features.Projects;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.People;

public record PersonResult(Guid MembershipId, string Name, string? Email, Role Role, string? CustomerName, List<ProjectRef> Projects, bool CanChange);
