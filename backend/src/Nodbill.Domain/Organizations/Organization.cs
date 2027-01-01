namespace Nodbill.Domain.Organizations;

/// <summary>An agency that uses Nodbill. Not the same thing as the Microsoft Entra directory tenant.</summary>
public class Organization
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
