using Nodbill.Domain.Projects;

namespace Nodbill.Application.Features.Tasks;

public record SaveTaskCommand(string? Title, Guid? AssigneeId, DateOnly? DueDate, decimal? PlannedHours, bool CustomerCanSee);

/// <summary>A customer gets no person and no hours. Team members get their own hours, managers all of them.</summary>
public record TaskResult(Guid Id, Guid ProjectId, string ProjectName, string Title, TaskState Status, DateOnly? DueDate, bool CustomerCanSee,
    Guid? AssigneeId, string? Assignee, decimal? PlannedHours, decimal? UsedHours, bool IsMine);
