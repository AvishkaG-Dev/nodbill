namespace Nodbill.Domain.Users;

/// <summary>A person. Belongs to no organization by itself.</summary>
public class User
{
    public Guid Id { get; set; }
    public required string DisplayName { get; set; }
    public string? Email { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
