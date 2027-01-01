using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;
using Nodbill.Api.Authorization;

namespace Nodbill.TestHost;

public record TestPerson(string Key, string Name, string Email, Guid ObjectId, string About);

/// <summary>
/// Test people for automated tests and design checks. Not part of the product. It issues tokens shaped like Entra tokens, so the API runs the same checks.
/// The key is made at start-up and never stored.
/// </summary>
public sealed class TestSignIn
{
    public static readonly Guid TenantId = Guid.Parse("00000000-0000-4000-8000-00000000d0d0");
    public const string Audience = "nodbill-test-api";
    public const string Issuer = "https://localhost/nodbill-test";

    public static readonly TestPerson[] People =
    [
        Person("dana", "Dana Cole", "dana@northpine.example", 1, "Owner, Northpine Agency"),
        Person("chris", "Chris Hale", "chris@northpine.example", 2, "Manager, Northpine Agency"),
        Person("sam", "Sam Lee", "sam@northpine.example", 3, "Team member, all three projects"),
        Person("jo", "Jo Park", "jo@northpine.example", 4, "Team member, cannot see Booking site"),
        Person("robin", "Robin Shah", "robin@northpine.example", 5, "Finance, Northpine Agency"),
        Person("alex", "Alex Morgan", "alex@harborbooks.example", 6, "Customer of both organizations"),
        Person("nina", "Nina Ross", "nina@redwood.example", 7, "Owner, Redwood Digital"),
        Person("kim", "Kim Reyes", "kim@example.com", 8, "Signed in, but not invited yet"),
        Person("pat", "Pat Quinn", "pat@example.com", 9, "New account, no organization"),
        Person("rae", "Rae Bell", "rae@example.com", 10, "New account, invited by link"),
    ];

    private readonly RsaSecurityKey _key = new(RSA.Create(2048)) { KeyId = "test" };
    public SecurityKey PublicKey => _key;

    public string CreateToken(TestPerson person, string? issuer = null, string? audience = null, string? scope = AccessPolicy.Scope,
        Guid? tenantId = null, DateTime? expires = null, SecurityKey? key = null)
    {
        var claims = new List<Claim>
        {
            new("tid", (tenantId ?? TenantId).ToString()), new("oid", person.ObjectId.ToString()),
            new("sub", person.ObjectId.ToString()), new("name", person.Name), new("email", person.Email),
        };
        if (scope is not null) claims.Add(new("scp", scope));
        var end = expires ?? DateTime.UtcNow.AddHours(1);
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(issuer ?? Issuer, audience ?? Audience, claims,
            end.AddHours(-2), end, new SigningCredentials(key ?? _key, SecurityAlgorithms.RsaSha256)));
    }

    private static TestPerson Person(string key, string name, string email, int number, string about) =>
        new(key, name, email, Guid.Parse($"00000000-0000-4000-8000-{number:d12}"), about);
}
