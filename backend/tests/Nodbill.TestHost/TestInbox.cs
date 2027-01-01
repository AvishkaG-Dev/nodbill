using System.Collections.Concurrent;
using Nodbill.Application.Abstractions.Messaging;

namespace Nodbill.TestHost;

public record TestEmail(string To, string OrganizationName, string InvitedBy, string Link);

/// <summary>Keeps emails in memory, so tests can open them.</summary>
public sealed class TestInbox(IConfiguration config) : IInvitationSender, INotificationSender
{
    private readonly ConcurrentQueue<TestEmail> _emails = new();
    private readonly ConcurrentQueue<NotificationEmail> _notifications = new();
    public bool IsReady => true;
    /// <summary>Makes sending notifications fail, like a mail server that is down.</summary>
    public bool IsDown { get; set; }
    public IEnumerable<TestEmail> Emails => _emails.Reverse();
    public IEnumerable<NotificationEmail> Notifications => _notifications.Reverse();

    public Task<bool> SendAsync(InvitationEmail email, CancellationToken ct)
    {
        _emails.Enqueue(new TestEmail(email.To, email.OrganizationName, email.InvitedBy, email.Link(config["App:PublicOrigin"]!)));
        return Task.FromResult(true);
    }

    public Task<bool> SendAsync(NotificationEmail email, CancellationToken ct)
    {
        if (!IsDown) _notifications.Enqueue(email);
        return Task.FromResult(!IsDown);
    }
}
