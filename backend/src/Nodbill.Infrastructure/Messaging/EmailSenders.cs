using Microsoft.Extensions.Configuration;
using Nodbill.Application.Abstractions.Messaging;

namespace Nodbill.Infrastructure.Messaging;

/// <summary>Email has no settings, so it stays off instead of pretending to send.</summary>
internal sealed class EmailNotSetUp : IInvitationSender, INotificationSender
{
    public bool IsReady => false;
    public Task<bool> SendAsync(InvitationEmail email, CancellationToken ct) => throw new InvalidOperationException("Email is not set up.");
    public Task<bool> SendAsync(NotificationEmail email, CancellationToken ct) => throw new InvalidOperationException("Email is not set up.");
}

/// <summary>Development without email settings: saves each email in a folder that Git ignores. An invitation link is a secret, so it never goes to a log.</summary>
internal sealed class FolderEmailSender(string folder, IConfiguration config) : IInvitationSender, INotificationSender
{
    public bool IsReady => true;
    public Task<bool> SendAsync(InvitationEmail email, CancellationToken ct) => SaveAsync(email.To, EmailWords.Create(email, config["App:PublicOrigin"]!), ct);
    public Task<bool> SendAsync(NotificationEmail email, CancellationToken ct) => SaveAsync(email.To, EmailWords.Create(email, config["App:PublicOrigin"]!), ct);

    private async Task<bool> SaveAsync(string to, EmailWords words, CancellationToken ct)
    {
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(Path.Combine(folder, $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.txt"), $"To: {to}\nSubject: {words.Subject}\n\n{words.Text}\n", ct);
        return true;
    }
}
