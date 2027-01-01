namespace Nodbill.Domain.Organizations;

/// <summary>An organization that uses Nodbill. Not the same thing as the Microsoft Entra directory tenant.</summary>
public class Organization
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    /// <summary>The person who registered this organization. Empty when the Nodbill operator made it. One per person.</summary>
    public Guid? CreatedByUserId { get; set; }
}
