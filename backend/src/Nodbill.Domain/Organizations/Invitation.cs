using Nodbill.Domain.Customers;
using Nodbill.Domain.Users;

namespace Nodbill.Domain.Organizations;

/// <summary>Works once, for one email address, until it ends.</summary>
public class Invitation
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Organization Organization { get; set; } = null!;
    /// <summary>Lower case and trimmed.</summary>
    public required string Email { get; set; }
    public Role Role { get; set; }
    public Guid? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    /// <summary>SHA-256 of the secret. The secret itself is never stored.</summary>
    public required byte[] SecretHash { get; set; }
    public Guid InvitedByUserId { get; set; }
    public User InvitedBy { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public DateTimeOffset? AcceptedAt { get; set; }
    public Guid? AcceptedByUserId { get; set; }
    public List<InvitationProject> Projects { get; set; } = [];

    public bool IsOpen(DateTimeOffset now) => AcceptedAt is null && RevokedAt is null && ExpiresAt > now;
    public bool IsFor(string? email) => email is not null && email == Email;
    public void Accept(Guid userId, DateTimeOffset now) => (AcceptedAt, AcceptedByUserId) = (now, userId);
}

public class InvitationProject
{
    public Guid OrganizationId { get; set; }
    public Guid InvitationId { get; set; }
    public Guid ProjectId { get; set; }
}
