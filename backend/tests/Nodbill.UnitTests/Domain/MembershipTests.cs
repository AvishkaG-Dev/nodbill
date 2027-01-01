using Nodbill.Domain.Organizations;

namespace Nodbill.UnitTests.Domain;

public class MembershipTests
{
    private static Membership With(Role role) => new() { Id = Guid.NewGuid(), Role = role };

    [Theory]
    [InlineData(Role.Owner, Role.Owner, true)]
    [InlineData(Role.Owner, Role.Finance, true)]
    [InlineData(Role.Admin, Role.Finance, true)]
    [InlineData(Role.Admin, Role.Owner, false)]
    public void Only_owners_change_owners(Role me, Role other, bool allowed) => Assert.Equal(allowed, With(me).CanChange(Guid.NewGuid(), other));

    [Fact]
    public void Nobody_changes_themselves()
    {
        var me = With(Role.Owner);
        Assert.False(me.CanChange(me.Id, me.Role));
    }

    [Fact]
    public void Only_owners_make_owners()
    {
        Assert.True(With(Role.Owner).CanGive(Role.Owner));
        Assert.False(With(Role.Admin).CanGive(Role.Owner));
        Assert.True(With(Role.Admin).CanGive(Role.Admin));
    }

    [Fact]
    public void Only_owners_and_admins_see_every_project() =>
        Assert.Equal([Role.Owner, Role.Admin], Enum.GetValues<Role>().Where(r => r.SeesAllProjects()));
}
