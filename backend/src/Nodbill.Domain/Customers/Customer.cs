namespace Nodbill.Domain.Customers;

public class Customer
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public required string Name { get; set; }
}
