using Nodbill.Domain.Projects;
using Nodbill.Domain.Users;

namespace Nodbill.Domain.Requests;

/// <summary>How far the work is. Billing is separate: see InvoiceRecord. Stored as text.</summary>
public enum RequestStatus { Submitted, Estimating, AwaitingDecision, Approved, Declined, InProgress, Done }

/// <summary>Where the customer asked, when a manager writes it down.</summary>
public enum RequestSource { WhatsApp, Email, Phone, Other }

/// <summary>Extra work that a customer asked for. Everyone on the project can see it, including the customer.</summary>
public class ChangeRequest
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public required string Title { get; set; }
    public string Details { get; set; } = "";
    public RequestStatus Status { get; set; }
    public RequestSource? Source { get; set; }
    public Guid CreatedByUserId { get; set; }
    public User CreatedBy { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }
    /// <summary>Filled in only while the status is Done.</summary>
    public DateTimeOffset? DoneAt { get; set; }
    public Guid? DoneByUserId { get; set; }
    public User? DoneBy { get; set; }
}
