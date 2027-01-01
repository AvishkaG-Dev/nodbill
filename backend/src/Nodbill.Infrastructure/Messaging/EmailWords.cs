using System.Globalization;
using System.Net;
using Nodbill.Application.Abstractions.Messaging;

namespace Nodbill.Infrastructure.Messaging;

/// <summary>The words of each email. Names and text come from people, so the HTML version encodes them.</summary>
internal sealed record EmailWords(string Subject, string Text, string Html)
{
    public static EmailWords Create(InvitationEmail email, string publicOrigin)
    {
        var (link, until) = (email.Link(publicOrigin), email.ExpiresAt.ToString("d MMMM yyyy", CultureInfo.InvariantCulture));
        var (inviter, organization, to) = (Encode(email.InvitedBy), Encode(email.OrganizationName), Encode(email.To));
        return new EmailWords(
            $"{email.InvitedBy} invited you to {email.OrganizationName}",
            $"""
            {email.InvitedBy} invited you to join {email.OrganizationName} on Nodbill.

            Join here: {link}

            Sign in or create your account with {email.To}. The link works once, until {until}.
            If you did not expect this email, you can ignore it.
            """,
            Page($"Join {organization}", $"{inviter} invited you to join <strong>{organization}</strong> on Nodbill.", $"Join {organization}", link,
                $"Sign in or create your account with <strong>{to}</strong>. The link works once, until {until}.", "If you did not expect this email, you can ignore it."));
    }

    public static EmailWords Create(NotificationEmail email, string publicOrigin)
    {
        var link = publicOrigin.TrimEnd('/') + email.Path;
        const string note = "A reply to this email is not read, and never approves anything.";
        return new EmailWords(email.Subject, $"{email.Body}\n\nOpen in Nodbill: {link}\n\n{note}\n",
            Page(Encode(email.Subject), Encode(email.Body).Replace("\n", "<br>"), "Open in Nodbill", link, note));
    }

    private static string Encode(string text) => WebUtility.HtmlEncode(text);

    private static string Page(string title, string text, string button, string link, params string[] notes) => $"""
        <!DOCTYPE html>
        <html lang="en">
        <body style="margin:0;padding:24px;background:#f4f6f6;font-family:Arial,sans-serif;color:#1c2b2a">
          <div style="max-width:480px;margin:0 auto;padding:32px;background:#ffffff;border-radius:12px">
            <h1 style="margin:0 0 16px;font-size:22px">{title}</h1>
            <p style="margin:0 0 24px;font-size:16px;line-height:1.5">{text}</p>
            <p style="margin:0 0 24px"><a href="{link}" style="display:inline-block;padding:12px 24px;background:#0f766e;color:#ffffff;font-size:16px;font-weight:bold;text-decoration:none;border-radius:8px">{button}</a></p>
            {string.Concat(notes.Select(note => $"<p style=\"margin:0 0 12px;font-size:14px;line-height:1.5;color:#55645f\">{note}</p>"))}
          </div>
        </body>
        </html>
        """;
}
