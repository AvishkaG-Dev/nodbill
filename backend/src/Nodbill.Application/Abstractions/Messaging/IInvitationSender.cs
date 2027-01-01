namespace Nodbill.Application.Abstractions.Messaging;

public record InvitationEmail(string To, string OrganizationName, string InvitedBy, Guid OrganizationId, string Secret, DateTimeOffset ExpiresAt)
{
    /// <summary>The secret comes after '#', so browsers never send it to a server and it stays out of request logs.</summary>
    public string Link(string publicOrigin) => $"{publicOrigin.TrimEnd('/')}/accept-invitation#{OrganizationId:N}.{Secret}";
}

public interface IInvitationSender
{
    bool IsReady { get; }
    /// <summary>Returns false when the email could not be sent. The reason is in the log.</summary>
    Task<bool> SendAsync(InvitationEmail email, CancellationToken ct);
}
