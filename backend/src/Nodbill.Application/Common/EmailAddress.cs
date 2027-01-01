using System.Net.Mail;

namespace Nodbill.Application.Common;

public static class EmailAddress
{
    public static string Normalize(string value) => value.Trim().ToLowerInvariant();
    public static bool IsValid(string email) => email.Length <= 320 && MailAddress.TryCreate(email, out var address) && address.Address == email;
}
