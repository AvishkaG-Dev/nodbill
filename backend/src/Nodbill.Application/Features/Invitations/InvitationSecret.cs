using System.Buffers.Text;
using System.Security.Cryptography;

namespace Nodbill.Application.Features.Invitations;

/// <summary>A link carries "organization.secret". Only the hash of the secret is stored.</summary>
public static class InvitationSecret
{
    public static (string Secret, byte[] Hash) Create()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return (Base64Url.EncodeToString(bytes), SHA256.HashData(bytes));
    }

    public static bool TryRead(string? token, out Guid organizationId, out byte[] hash)
    {
        (organizationId, hash) = (default, []);
        var parts = (token ?? "").Split('.');
        if (parts.Length != 2 || parts[1].Length != 43 || !Guid.TryParseExact(parts[0], "N", out organizationId) || !Base64Url.IsValid(parts[1])) return false;
        hash = SHA256.HashData(Base64Url.DecodeFromChars(parts[1]));
        return true;
    }
}
