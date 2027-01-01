using Nodbill.Domain.Organizations;

namespace Nodbill.Application.Abstractions.Identity;

/// <summary>
/// The signed-in person and the organization they have open. Any service can ask for it.
/// Reading something that was not checked throws, so a forgotten check never lets anyone in.
/// </summary>
public interface IUserContext
{
    Guid UserId { get; }
    string DisplayName { get; }
    /// <summary>The saved address. To decide what someone may do, use <see cref="SignInEmail"/>.</summary>
    string? Email { get; }
    /// <summary>The address Entra checked for this sign-in. Empty when the token came without one.</summary>
    string? SignInEmail { get; }

    /// <summary>The selected organization, once the person's membership was checked. Every query is limited to it.</summary>
    Guid CurrentOrganizationId { get; }
    Membership Membership { get; }
    Role Role { get; }
}
