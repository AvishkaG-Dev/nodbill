namespace Nodbill.Contracts.Time;

public enum HoursLevel { Ok, Low, Full, Over }
/// <summary>Hours are empty for people who may not see the total.</summary>
public record ProjectTimeResponse(decimal? PlannedHours, decimal? UsedHours, decimal? HoursLeft, decimal? HoursOver, HoursLevel? Level,
    DateOnly? DueDate, int? WorkingDaysLeft, IReadOnlyList<ExtraWorkTimeResponse> ExtraWork);
public record ExtraWorkTimeResponse(Guid RequestId, int Number, string Title, decimal PlannedHours, decimal UsedHours);
public record ProjectHoursResponse(Guid ProjectId, string ProjectName, string CustomerName, decimal PlannedHours, decimal UsedHours, decimal HoursLeft, decimal HoursOver, HoursLevel Level);
public record TimeEntryResponse(Guid Id, Guid ProjectId, string ProjectName, Guid? TaskId, Guid? RequestId, string Work, string Person, decimal Hours, DateOnly Date, string Note, bool CanRemove);
public record AddTimeRequest(Guid? TaskId, Guid? RequestId, decimal Hours, DateOnly Date, string? Note);
