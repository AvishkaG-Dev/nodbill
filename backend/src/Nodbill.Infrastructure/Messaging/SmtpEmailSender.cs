using System.Net.Sockets;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;
using Nodbill.Application.Abstractions.Messaging;

namespace Nodbill.Infrastructure.Messaging;

/// <summary>Sends real email. The connection is always encrypted, except to a mail server on this computer.</summary>
internal sealed class SmtpEmailSender(EmailSettings settings, IConfiguration config, ILogger<SmtpEmailSender> logger) : IInvitationSender, INotificationSender
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

    public bool IsReady => true;

    public Task<bool> SendAsync(InvitationEmail email, CancellationToken ct) => SendAsync(email.To, EmailWords.Create(email, config["App:PublicOrigin"]!), email.OrganizationId);
    public Task<bool> SendAsync(NotificationEmail email, CancellationToken ct) => SendAsync(email.To, EmailWords.Create(email, config["App:PublicOrigin"]!), email.OrganizationId);

    private async Task<bool> SendAsync(string to, EmailWords words, Guid organizationId)
    {
        using var message = new MimeMessage { Subject = words.Subject };
        message.From.Add(settings.From);
        message.To.Add(new MailboxAddress(null, to));
        message.Body = new BodyBuilder { TextBody = words.Text, HtmlBody = words.Html }.ToMessageBody();

        // What it is about is saved by now, so the email still goes out when the person closes the page.
        using var timeout = new CancellationTokenSource(Limit);
        try
        {
            using var client = new SmtpClient();
            await client.ConnectAsync(settings.Host, settings.Port, Security(), timeout.Token);
            if (settings.Username is not null) await client.AuthenticateAsync(settings.Username, settings.Password ?? "", timeout.Token);
            await client.SendAsync(message, timeout.Token);
            // Sent. A problem while saying goodbye does not matter.
            try { await client.DisconnectAsync(true, timeout.Token); } catch (Exception e) when (IsDeliveryProblem(e)) { }
            return true;
        }
        catch (Exception e) when (IsDeliveryProblem(e))
        {
            // No exception object: a refusal can repeat the recipient's address. The type and code are enough to find the cause.
            logger.LogError("An email was not sent. {Error}, code {Code}, organization {OrganizationId}",
                e.GetType().Name, (e as SmtpCommandException)?.StatusCode, organizationId);
            return false;
        }
    }

    private SecureSocketOptions Security() => settings switch
    {
        { Host: "localhost" or "127.0.0.1" } => SecureSocketOptions.None,
        { Port: 465 } => SecureSocketOptions.SslOnConnect,
        _ => SecureSocketOptions.StartTls,
    };

    private static bool IsDeliveryProblem(Exception e) => e is CommandException or ProtocolException or AuthenticationException
        or SslHandshakeException or SocketException or IOException or OperationCanceledException or NotSupportedException;
}
