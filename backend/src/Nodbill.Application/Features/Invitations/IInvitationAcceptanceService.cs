using Nodbill.Application.Common;

namespace Nodbill.Application.Features.Invitations;

/// <summary>Invitations as the invited person sees them, before they belong to the organization.</summary>
public interface IInvitationAcceptanceService
{
    /// <summary>Who invited the person, and to which organization. Needs no sign-in.</summary>
    Task<Result<InvitationPreview>> PreviewAsync(string? token, CancellationToken ct);

    /// <summary>Open invitations sent to the email the person signed in with. Seeing one gives no access: it still has to be accepted.</summary>
    Task<List<MyInvitation>> ListMineAsync(CancellationToken ct);

    /// <summary>Joins with the secret from the link. Returns the organization.</summary>
    Task<Result<Guid>> AcceptByLinkAsync(string? token, CancellationToken ct);

    /// <summary>Joins with an invitation the person found after signing in, without the link. Returns the organization.</summary>
    Task<Result<Guid>> AcceptMineAsync(Guid invitationId, CancellationToken ct);
}
