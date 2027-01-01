namespace Nodbill.Contracts.Requests;

public enum RequestState { Submitted }
public enum RequestOrigin { WhatsApp, Email, Phone, Other }

public record SubmitRequestRequest(Guid ProjectId, string? Title, string? Details, RequestOrigin? Source);
public record RequestResponse(Guid Id, string Title, RequestState Status, Guid ProjectId, string ProjectName, string CustomerName, string CreatedBy, DateTimeOffset CreatedAt);
public record RequestFileResponse(Guid Id, string Name, long Size, bool CustomerCanSee, string AddedBy, DateTimeOffset AddedAt);
public record RequestDetailsResponse(Guid Id, string Title, RequestState Status, Guid ProjectId, string ProjectName, string CustomerName, string CreatedBy, DateTimeOffset CreatedAt,
    string Details, RequestOrigin? Source, IReadOnlyList<RequestFileResponse> Files, bool CanAddFiles);
