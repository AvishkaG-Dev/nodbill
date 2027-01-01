using Nodbill.Domain.Organizations;

namespace Nodbill.UnitTests.Domain;

public class InvitationTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 4, 9, 0, 0, TimeSpan.Zero);
    private static Invitation New() => new() { Email = "jo@example.com", SecretHash = [], CreatedAt = Now, ExpiresAt = Now + Invitation.Lifetime };

    [Fact]
    public void It_ends_after_seven_days()
    {
        Assert.True(New().IsOpen(Now.AddDays(7).AddSeconds(-1)));
        Assert.False(New().IsOpen(Now.AddDays(7)));
    }

    [Fact]
    public void It_closes_when_used_or_cancelled()
    {
        var used = New();
        used.Accept(Guid.NewGuid(), Now);
        Assert.False(used.IsOpen(Now));
        var cancelled = New();
        cancelled.RevokedAt = Now;
        Assert.False(cancelled.IsOpen(Now));
    }

    [Theory, InlineData("jo@example.com", true), InlineData("other@example.com", false), InlineData(null, false)]
    public void It_is_for_one_email(string? email, bool expected) => Assert.Equal(expected, New().IsFor(email));
}
