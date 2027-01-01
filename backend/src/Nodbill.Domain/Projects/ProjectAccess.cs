using Nodbill.Domain.Organizations;

namespace Nodbill.Domain.Projects;

/// <summary>One person added to one project. Owners and admins see every project without this.</summary>
public class ProjectAccess
{
    public Guid OrganizationId { get; set; }
    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public Guid MembershipId { get; set; }
    public Membership Membership { get; set; } = null!;
    public DateTimeOffset AddedAt { get; set; }
}
