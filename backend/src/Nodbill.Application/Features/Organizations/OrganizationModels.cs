using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Organizations;

public record OrganizationResult(Guid Id, string Name, Role Role, string? CustomerName, int ProjectCount);
