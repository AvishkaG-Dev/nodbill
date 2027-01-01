using Nodbill.Domain.Projects;
using Nodbill.Domain.Users;

namespace Nodbill.Domain.Requests;

/// <summary>Later steps, from estimating to done, arrive with their own features. Stored as text.</summary>
public enum RequestStatus { Submitted, Estimating, AwaitingDecision, Approved, Declined }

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
}
