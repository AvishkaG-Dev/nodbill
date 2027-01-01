using Microsoft.Extensions.Configuration;
using MimeKit;

namespace Nodbill.Infrastructure.Messaging;

/// <summary>The "Email" section. Any SMTP service works, such as Gmail for testing or Resend with your own domain.</summary>
internal sealed record EmailSettings(string Host, int Port, string? Username, string? Password, MailboxAddress From)
{
    /// <summary>Returns nothing when email is not set up. A wrong sender or port gives a clear error instead.</summary>
    public static EmailSettings? Read(IConfiguration config)
    {
        var section = config.GetSection("Email");
        string? Value(string key) => section[key]?.Trim() is { Length: > 0 } value && !value.StartsWith("<", StringComparison.Ordinal) ? value : null;

        // The password is filled in last, so until then email counts as not set up.
        if (Value("Host") is not { } host || (section["Password"] is not null && Value("Password") is null)) return null;
        if (!MailboxAddress.TryParse(Value("From"), out var from) || !from.Address.Contains('@'))
            throw new InvalidOperationException("Email:From is missing or not valid. Use a form such as: Nodbill <name@example.com>. See docs/email-setup.md.");
        if (!int.TryParse(Value("Port") ?? "587", out var port)) throw new InvalidOperationException("Email:Port is not a number. See docs/email-setup.md.");
        return new EmailSettings(host, port, Value("Username"), Value("Password"), from);
    }
}
