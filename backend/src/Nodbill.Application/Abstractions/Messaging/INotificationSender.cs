namespace Nodbill.Application.Abstractions.Messaging;

/// <param name="Path">Where the button leads, such as /{orgId}/requests/{id}. The person must sign in there as usual.</param>
public record NotificationEmail(string To, string Subject, string Body, string Path, Guid OrganizationId);

/// <summary>Emails about work. They inform: nothing can be approved by email.</summary>
public interface INotificationSender
{
    bool IsReady { get; }
    /// <summary>Returns false when the email could not be sent. The reason is in the log.</summary>
    Task<bool> SendAsync(NotificationEmail email, CancellationToken ct);
}
