using Nodbill.Api.Controllers;
using Nodbill.Application.Features.Invitations;
using Nodbill.Contracts.Common;
using Nodbill.Domain.Organizations;

namespace Nodbill.UnitTests.Application;

public class InvitationSecretTests
{
    [Fact]
    public void A_new_secret_reads_back_to_the_same_hash()
    {
        var organization = Guid.NewGuid();
        var (secret, hash) = InvitationSecret.Create();
        Assert.True(InvitationSecret.TryRead($"{organization:N}.{secret}", out var readOrganization, out var readHash));
        Assert.Equal(organization, readOrganization);
        Assert.Equal(hash, readHash);
    }

    [Theory, InlineData(null), InlineData(""), InlineData("x"), InlineData("a.b.c"), InlineData("00000000000040008000000000000001.short"), InlineData("00000000000040008000000000000001.!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!!")]
    public void Broken_links_are_refused(string? token) => Assert.False(InvitationSecret.TryRead(token, out _, out _));

    [Fact]
    public void Every_user_level_has_the_same_name_in_the_API()
    {
        Assert.Equal(Enum.GetNames<Role>(), Enum.GetNames<UserRole>());
        Assert.All(Enum.GetValues<Role>(), r => Assert.Equal(r, r.ToContract().ToDomain()));
    }
}
