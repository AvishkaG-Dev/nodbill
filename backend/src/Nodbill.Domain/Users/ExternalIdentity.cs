namespace Nodbill.Domain.Users;

/// <summary>Links a person to the sign-in service. The directory tenant and object ID pair is the key, never the email.</summary>
public class ExternalIdentity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public Guid TenantId { get; set; }
    public Guid ObjectId { get; set; }
}
