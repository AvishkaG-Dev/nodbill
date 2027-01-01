using Nodbill.Application.Common;

namespace Nodbill.Application.Features.Organizations;

/// <summary>Registers and shows organizations.</summary>
public interface IOrganizationService
{
    /// <summary>The signed-in person registers their own organization and becomes its owner. One per person, so a repeated request is safe.</summary>
    Task<Result<Guid>> CreateAsync(string? name, CancellationToken ct);

    /// <summary>The open organization, as the person sees it.</summary>
    Task<OrganizationResult> GetAsync(CancellationToken ct);
}
