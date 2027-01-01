using Nodbill.Domain.Customers;
using Nodbill.Domain.Users;

namespace Nodbill.Domain.Organizations;

/// <summary>A person's place in one organization.</summary>
public class Membership
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Organization Organization { get; set; } = null!;
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public Role Role { get; set; }
    /// <summary>Set only for customer roles.</summary>
    public Guid? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public DateTimeOffset JoinedAt { get; set; }
    /// <summary>When set, the person has no access. The row stays, so past work keeps its author.</summary>
    public DateTimeOffset? RemovedAt { get; set; }

    /// <summary>Nobody changes themselves, so whoever makes a change always remains: an organization cannot lose its last owner.</summary>
    public bool CanChange(Guid membershipId, Role currentRole) => membershipId != Id && (currentRole != Role.Owner || Role == Role.Owner);

    /// <summary>Only an owner can make someone an owner.</summary>
    public bool CanGive(Role role) => role != Role.Owner || Role == Role.Owner;

    public void JoinWith(Invitation invitation, DateTimeOffset now) =>
        (Role, CustomerId, JoinedAt, RemovedAt) = (invitation.Role, invitation.CustomerId, now, null);
}
