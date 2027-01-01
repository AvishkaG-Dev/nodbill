namespace Nodbill.Domain.Customers;

public class Customer
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public required string Name { get; set; }
    /// <summary>The person to talk to. Only a note: it gives no access until they are invited.</summary>
    public string? ContactName { get; set; }
    public string? ContactEmail { get; set; }
}
