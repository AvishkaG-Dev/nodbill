using Nodbill.Domain.Projects;

namespace Nodbill.Application.Features.Time;

/// <summary>The budget is empty without agreed hours, and for people who may not see the total.</summary>
public record ProjectTimeResult(TimeBudget? Budget, decimal? UsedHours, DateOnly? DueDate, int? WorkingDaysLeft, List<ExtraWorkTime> ExtraWork);
public record ExtraWorkTime(Guid RequestId, int Number, string Title, decimal PlannedHours, decimal UsedHours);
public record ProjectBudgetResult(Guid ProjectId, string ProjectName, string CustomerName, TimeBudget Budget);
public record TimeEntryResult(Guid Id, Guid ProjectId, string ProjectName, Guid? TaskId, Guid? RequestId, string Work, string Person, decimal Hours, DateOnly Date, string Note, bool CanRemove);
public record AddTimeCommand(Guid? TaskId, Guid? RequestId, decimal Hours, DateOnly Date, string? Note);
