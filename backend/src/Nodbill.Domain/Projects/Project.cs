using Nodbill.Domain.Customers;

namespace Nodbill.Domain.Projects;

public class Project
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public required string Name { get; set; }
    public DateOnly? DueDate { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }
}
