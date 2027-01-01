using System.Globalization;
using System.Net;
using Nodbill.Application.Abstractions.Messaging;

namespace Nodbill.Infrastructure.Messaging;

/// <summary>The words of the invitation email. Names come from people, so the HTML version encodes them.</summary>
internal sealed record InvitationMessage(string Subject, string Text, string Html)
{
    public static InvitationMessage Create(InvitationEmail email, string publicOrigin)
    {
        var (link, until) = (email.Link(publicOrigin), email.ExpiresAt.ToString("d MMMM yyyy", CultureInfo.InvariantCulture));
        var (inviter, organization, to) = (WebUtility.HtmlEncode(email.InvitedBy), WebUtility.HtmlEncode(email.OrganizationName), WebUtility.HtmlEncode(email.To));
        return new InvitationMessage(
            $"{email.InvitedBy} invited you to {email.OrganizationName}",
            $"""
            {email.InvitedBy} invited you to join {email.OrganizationName} on Nodbill.

            Join here: {link}

            Sign in or create your account with {email.To}. The link works once, until {until}.
            If you did not expect this email, you can ignore it.
            """,
            $"""
            <!DOCTYPE html>
            <html lang="en">
            <body style="margin:0;padding:24px;background:#f4f6f6;font-family:Arial,sans-serif;color:#1c2b2a">
              <div style="max-width:480px;margin:0 auto;padding:32px;background:#ffffff;border-radius:12px">
                <h1 style="margin:0 0 16px;font-size:22px">Join {organization}</h1>
                <p style="margin:0 0 24px;font-size:16px;line-height:1.5">{inviter} invited you to join <strong>{organization}</strong> on Nodbill.</p>
                <p style="margin:0 0 24px"><a href="{link}" style="display:inline-block;padding:12px 24px;background:#0f766e;color:#ffffff;font-size:16px;font-weight:bold;text-decoration:none;border-radius:8px">Join {organization}</a></p>
                <p style="margin:0 0 12px;font-size:14px;line-height:1.5">Sign in or create your account with <strong>{to}</strong>. The link works once, until {until}.</p>
                <p style="margin:0;font-size:14px;line-height:1.5;color:#55645f">If you did not expect this email, you can ignore it.</p>
              </div>
            </body>
            </html>
            """);
    }
}
