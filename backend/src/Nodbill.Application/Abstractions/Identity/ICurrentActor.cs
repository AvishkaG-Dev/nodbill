namespace Nodbill.Application.Abstractions.Identity;

/// <summary>The checked identity from the sign-in token. Says who someone is, not what they may do.</summary>
public interface ICurrentActor
{
    Guid TenantId { get; }
    Guid ObjectId { get; }
    string? Name { get; }
    /// <summary>Lower case and trimmed.</summary>
    string? Email { get; }
}
