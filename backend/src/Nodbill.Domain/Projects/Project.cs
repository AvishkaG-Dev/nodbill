using Nodbill.Domain.Customers;

namespace Nodbill.Domain.Projects;

public class Project
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public required string Name { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? DueDate { get; set; }
    public string Currency { get; set; } = "USD";
    /// <summary>Used for new quotes. A sent quote keeps the rate it was sent with.</summary>
    public decimal HourlyRate { get; set; }
    /// <summary>The price agreed at the start, without extra work.</summary>
    public decimal? AgreedPrice { get; set; }
    /// <summary>What the agreed price covers, and what it does not.</summary>
    public string AgreedScope { get; set; } = "";
    public decimal? PlannedHours { get; set; }
    /// <summary>Lets the customer see hours. Off unless someone turns it on.</summary>
    public bool ShareHours { get; set; }
    public DateTimeOffset? ArchivedAt { get; set; }
}
