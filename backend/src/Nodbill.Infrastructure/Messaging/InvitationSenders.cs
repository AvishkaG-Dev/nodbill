using Microsoft.Extensions.Configuration;
using Nodbill.Application.Abstractions.Messaging;

namespace Nodbill.Infrastructure.Messaging;

/// <summary>Email has no settings, so invitations stay off instead of pretending to send.</summary>
internal sealed class EmailNotSetUp : IInvitationSender
{
    public bool IsReady => false;
    public Task<bool> SendAsync(InvitationEmail email, CancellationToken ct) => throw new InvalidOperationException("Email is not set up.");
}

/// <summary>Development without email settings: saves each email in a folder that Git ignores. The link is a secret, so it never goes to a log.</summary>
internal sealed class FolderInvitationSender(string folder, IConfiguration config) : IInvitationSender
{
    public bool IsReady => true;

    public async Task<bool> SendAsync(InvitationEmail email, CancellationToken ct)
    {
        var message = InvitationMessage.Create(email, config["App:PublicOrigin"]!);
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.txt"),
            $"To: {email.To}\nSubject: {message.Subject}\n\n{message.Text}\n", ct);
        return true;
    }
}
