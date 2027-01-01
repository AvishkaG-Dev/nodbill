using Nodbill.Domain.Users;

namespace Nodbill.Domain.Requests;

/// <summary>The facts about a file. Its content is in the file store, under <see cref="StorageKey"/>.</summary>
public class RequestFile
{
    public Guid Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid RequestId { get; set; }
    public ChangeRequest Request { get; set; } = null!;
    public required string Name { get; set; }
    public required string ContentType { get; set; }
    public long Size { get; set; }
    /// <summary>The customer side added it. Files from the team are for the team only.</summary>
    public bool CustomerCanSee { get; set; }
    public Guid AddedByUserId { get; set; }
    public User AddedBy { get; set; } = null!;
    public DateTimeOffset AddedAt { get; set; }

    /// <summary>Made only from IDs, so a file name can never choose where something is stored.</summary>
    public string StorageKey => $"{OrganizationId:N}/{Id:N}";
}
