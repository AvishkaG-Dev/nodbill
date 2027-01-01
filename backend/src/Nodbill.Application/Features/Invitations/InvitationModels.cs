using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.Invitations;

public record SendInvitationCommand(string Email, Role Role, Guid? CustomerId, IReadOnlyCollection<Guid> ProjectIds);
public record InvitationResult(Guid Id, string Email, Role Role, string? CustomerName, DateTimeOffset ExpiresAt);
public record InvitationPreview(string OrganizationName, string InvitedBy, string Email, Role Role, string? CustomerName, DateTimeOffset ExpiresAt);
public record MyInvitation(Guid Id, string OrganizationName, string InvitedBy, Role Role, string? CustomerName, DateTimeOffset ExpiresAt);
