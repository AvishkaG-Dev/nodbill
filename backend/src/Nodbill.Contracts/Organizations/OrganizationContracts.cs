using Nodbill.Contracts.Common;
using Nodbill.Contracts.Projects;

namespace Nodbill.Contracts.Organizations;

public record OrganizationResponse(Guid Id, string Name, UserRole Role, string? CustomerName, int ProjectCount);
public record CreateOrganizationRequest(string? Name);
public record CreateOrganizationResponse(Guid OrganizationId);
public record PersonResponse(Guid MembershipId, string Name, string? Email, UserRole Role, string? CustomerName, IReadOnlyList<ProjectRefResponse> Projects, bool CanChange);
public record ChangeRoleRequest(UserRole Role);
public record SendInvitationRequest(string? Email, UserRole Role, Guid? CustomerId, IReadOnlyList<Guid>? ProjectIds);
public record InvitationResponse(Guid Id, string Email, UserRole Role, string? CustomerName, DateTimeOffset ExpiresAt);
public record InvitationTokenRequest(string? Token);
public record InvitationPreviewResponse(string OrganizationName, string InvitedBy, string Email, UserRole Role, string? CustomerName, DateTimeOffset ExpiresAt);
public record MyInvitationResponse(Guid Id, string OrganizationName, string InvitedBy, UserRole Role, string? CustomerName, DateTimeOffset ExpiresAt);
public record AcceptInvitationResponse(Guid OrganizationId);
