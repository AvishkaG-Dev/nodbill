using Nodbill.Domain.Organizations;

namespace Nodbill.Domain.Projects;

public enum TaskState { ToDo, InProgress, Done }

/// <summary>Work that is part of the agreed price. Extra work is a ChangeRequest and needs a quote.</summary>
public class ProjectTask
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public required string Title { get; set; }
    public Guid? AssigneeId { get; set; }
    public Membership? Assignee { get; set; }
    public DateOnly? DueDate { get; set; }
    public decimal? PlannedHours { get; set; }
    public TaskState Status { get; set; }
    /// <summary>Lets the customer see the name, date and status. Off until someone shares it.</summary>
    public bool CustomerCanSee { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
