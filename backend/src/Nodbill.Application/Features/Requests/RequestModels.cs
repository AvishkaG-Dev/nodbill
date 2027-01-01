using Nodbill.Domain.Requests;

namespace Nodbill.Application.Features.Requests;

public record SubmitRequestCommand(Guid ProjectId, string? Title, string? Details, RequestSource? Source);
public record AddFileCommand(Guid RequestId, string? Name, long Size, Stream Content);
public record RequestResult(Guid Id, string Title, RequestStatus Status, Guid ProjectId, string ProjectName, string CustomerName, string CreatedBy, DateTimeOffset CreatedAt,
    decimal? Amount, string? Currency, int? Number, DateTimeOffset? DoneAt, string? DoneBy, bool CanBeInvoiced, InvoiceResult? Invoice);
public record InvoiceResult(string Number, DateOnly Date);
public record RequestFileResult(Guid Id, string Name, long Size, bool CustomerCanSee, string AddedBy, DateTimeOffset AddedAt);
public record RequestDetailsResult(RequestResult Request, string Details, RequestSource? Source, List<RequestFileResult> Files, bool CanAddFiles);
public record FileContent(Stream Content, string Name, string ContentType);
