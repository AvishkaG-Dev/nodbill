using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Abstractions.Persistence;

/// <summary>Who is asking, and in which agency. PostgreSQL receives the same values for row-level security.</summary>
public sealed class AccessScope
{
    public Guid? UserId { get; set; }
    public Guid? OrganizationId { get; set; }
    /// <summary>Set once access to the agency has been checked.</summary>
    public Membership? Membership { get; set; }
}
