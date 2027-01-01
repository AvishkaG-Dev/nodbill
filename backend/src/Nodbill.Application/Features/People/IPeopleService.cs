using Nodbill.Application.Common;
using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Features.People;

/// <summary>Everyone in one organization. Owners and admins only.</summary>
public interface IPeopleService
{
    Task<Result<List<PersonResult>>> ListAsync(CancellationToken ct);

    /// <summary>Only owners change owners, and nobody changes themselves.</summary>
    Task<Result<Done>> ChangeRoleAsync(Guid membershipId, Role role, CancellationToken ct);

    /// <summary>Ends the person's access at once.</summary>
    Task<Result<Done>> RemoveAsync(Guid membershipId, CancellationToken ct);
}
