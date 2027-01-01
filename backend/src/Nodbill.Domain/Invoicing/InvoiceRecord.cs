using Nodbill.Domain.Requests;
using Nodbill.Domain.Users;

namespace Nodbill.Domain.Invoicing;

/// <summary>An invoice made in another program, for the full approved price of one piece of extra work. It says nothing about payment.</summary>
public class InvoiceRecord
{
    public const int MaxNumber = 50;

    public Guid Id { get; init; }
    public Guid OrganizationId { get; init; }
    public Guid RequestId { get; init; }
    public ChangeRequest Request { get; init; } = null!;
    public required string Number { get; init; }
    public DateOnly Date { get; init; }
    public Guid RecordedByUserId { get; init; }
    public User RecordedBy { get; init; } = null!;
    public DateTimeOffset RecordedAt { get; init; }
    /// <summary>A mistake is removed, never changed. The old record stays.</summary>
    public DateTimeOffset? RemovedAt { get; set; }
    public Guid? RemovedByUserId { get; set; }
}
