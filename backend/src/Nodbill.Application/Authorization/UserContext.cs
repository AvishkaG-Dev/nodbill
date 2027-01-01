using Nodbill.Application.Abstractions.Identity;
using Nodbill.Domain.Organizations;
using Nodbill.Domain.Users;

namespace Nodbill.Application.Authorization;

/// <summary>
/// One per request. Services read it through <see cref="IUserContext"/>; only sign-in and opening an organization change it.
/// The global organization filter and PostgreSQL row-level security use the same values.
/// </summary>
public sealed class UserContext : IUserContext
{
    private User? _user;
    private Membership? _membership;

    /// <summary>Empty before sign-in.</summary>
    public Guid? CurrentUserId => _user?.Id;
    /// <summary>What the global filter and PostgreSQL use. Empty outside an organization. Having a value does not prove membership: only <see cref="Membership"/> does.</summary>
    public Guid? FilterOrganizationId { get; private set; }
    public string? SignInEmail { get; private set; }

    public Guid UserId => SignedIn.Id;
    public string DisplayName => SignedIn.DisplayName;
    public string? Email => SignedIn.Email;
    public Membership Membership => _membership ?? throw new InvalidOperationException("Access to the organization was not checked for this request.");
    public Guid CurrentOrganizationId => Membership.OrganizationId;
    public Role Role => Membership.Role;

    private User SignedIn => _user ?? throw new InvalidOperationException("Nobody is signed in.");

    public void SignIn(User user, string? signInEmail) => (_user, SignInEmail) = (user, signInEmail);

    /// <summary>Limits every query to one organization. Gives no access by itself.</summary>
    public void UseOrganization(Guid organizationId) => (FilterOrganizationId, _membership) = (organizationId, null);
    public void LeaveOrganization() => (FilterOrganizationId, _membership) = (null, null);
    public void SetMembership(Membership membership) => (FilterOrganizationId, _membership) = (membership.OrganizationId, membership);
}
