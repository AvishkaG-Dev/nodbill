using System.Collections.Concurrent;
using Nodbill.Application.Abstractions.Messaging;

namespace Nodbill.TestHost;

public record TestEmail(string To, string OrganizationName, string InvitedBy, string Link);

/// <summary>Keeps invitations in memory, so tests can open them.</summary>
public sealed class TestInbox(IConfiguration config) : IInvitationSender
{
    private readonly ConcurrentQueue<TestEmail> _emails = new();
    public bool IsReady => true;
    public IEnumerable<TestEmail> Emails => _emails.Reverse();

    public Task<bool> SendAsync(InvitationEmail email, CancellationToken ct)
    {
        _emails.Enqueue(new TestEmail(email.To, email.OrganizationName, email.InvitedBy, email.Link(config["App:PublicOrigin"]!)));
        return Task.FromResult(true);
    }
}
