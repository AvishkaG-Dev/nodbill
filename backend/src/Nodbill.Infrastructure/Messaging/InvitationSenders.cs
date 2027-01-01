using Microsoft.Extensions.Configuration;
using Nodbill.Application.Abstractions.Messaging;

namespace Nodbill.Infrastructure.Messaging;

/// <summary>Until real email is added in Step 3, invitations stay off instead of pretending to send.</summary>
internal sealed class EmailNotSetUp : IInvitationSender
{
    public bool IsReady => false;
    public Task SendAsync(InvitationEmail email, CancellationToken ct) => throw new InvalidOperationException("Email is not set up.");
}

/// <summary>Development only: saves each email in a folder that Git ignores. The link is a secret, so it never goes to a log.</summary>
internal sealed class FolderInvitationSender(string folder, IConfiguration config) : IInvitationSender
{
    public bool IsReady => true;

    public async Task SendAsync(InvitationEmail email, CancellationToken ct)
    {
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.txt"),
            $"To: {email.To}\nSubject: {email.InvitedBy} invited you to {email.OrganizationName}\n\n{email.Link(config["App:PublicOrigin"]!)}\n", ct);
    }
}
