namespace Nodbill.Contracts.Tasks;

public enum TaskStep { ToDo, InProgress, Done }
public record SaveTaskRequest(string? Title, Guid? AssigneeId, DateOnly? DueDate, decimal? PlannedHours, bool Shared);
public record MoveTaskRequest(TaskStep Status);
/// <summary>Customers get no person and no hours. Team members get their own used hours.</summary>
public record TaskResponse(Guid Id, Guid ProjectId, string ProjectName, string Title, TaskStep Status, DateOnly? DueDate, bool Shared,
    Guid? AssigneeId, string? Assignee, decimal? PlannedHours, decimal? UsedHours, bool Mine);
