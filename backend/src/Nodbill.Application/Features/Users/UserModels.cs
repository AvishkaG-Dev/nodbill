using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Users;

public record OrganizationSummary(Guid Id, string Name, Role Role);
public record MeResult(Guid Id, string Name, string? Email, List<OrganizationSummary> Organizations);
