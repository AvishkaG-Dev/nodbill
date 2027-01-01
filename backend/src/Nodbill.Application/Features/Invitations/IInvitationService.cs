using Nodbill.Application.Common;

namespace Nodbill.Application.Features.Invitations;

/// <summary>Invitations that one organization sends. Owners and admins only.</summary>
public interface IInvitationService
{
    /// <summary>Invitations that are still open.</summary>
    Task<Result<List<InvitationResult>>> ListAsync(CancellationToken ct);

    /// <summary>Replaces an older open invitation to the same email.</summary>
    Task<Result<InvitationResult>> SendAsync(SendInvitationCommand command, CancellationToken ct);

    Task<Result<Done>> CancelAsync(Guid invitationId, CancellationToken ct);
}
