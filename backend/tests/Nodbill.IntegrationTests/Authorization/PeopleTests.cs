using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Nodbill.TestHost;
using static Nodbill.IntegrationTests.ApiFixture;

namespace Nodbill.IntegrationTests.Authorization;

public class PeopleTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static TestPerson NewPerson(string name) => new(name, name, $"{name}@example.com", Guid.NewGuid(), "");

    private async Task<HttpClient> Join(string name, string role, Guid? customerId = null, params Guid[] projects)
    {
        var client = api.As(NewPerson(name));
        var token = await api.InviteAsync(api.As("dana"), Seed.Northpine, $"{name}@example.com", role, customerId, projects);
        (await Accept(client, token)).EnsureSuccessStatusCode();
        return client;
    }

    private static Task<HttpResponseMessage> Accept(HttpClient client, string token) => client.PostAsJsonAsync("/api/v1/invitations/accept", new { token });

    private async Task<Guid> MembershipOf(string email)
    {
        await using var db = api.OwnerDb();
        return await db.Memberships.Where(m => m.User.Email == email && m.OrganizationId == Seed.Northpine).Select(m => m.Id).SingleAsync();
    }

    [Fact]
    public async Task An_invitation_works_once_for_the_right_person()
    {
        var token = await api.InviteAsync(api.As("dana"), Seed.Northpine, "Once@Example.com".ToLowerInvariant(), "teamMember", null, Seed.LoyaltyApp);
        var other = api.As(NewPerson("other"));
        Assert.Equal(HttpStatusCode.Forbidden, (await Accept(other, token)).StatusCode);
        Assert.Empty(await AccessTests.Names(other, "/api/v1/me", "organizations"));

        var right = api.As(NewPerson("once"));
        // Two clicks at the same moment.
        var both = await Task.WhenAll(Accept(right, token), Accept(right, token));
        Assert.All(both, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(["Loyalty app"], await AccessTests.Names(right, Org(Seed.Northpine, "/projects")));
        Assert.Equal(HttpStatusCode.Gone, (await Accept(other, token)).StatusCode);
        Assert.Equal(HttpStatusCode.Gone, (await api.CreateClient().PostAsJsonAsync("/api/v1/invitations/preview", new { token })).StatusCode);
        // The same email in a different account is still a different person.
        Assert.Equal(HttpStatusCode.Gone, (await Accept(api.As(NewPerson("once")), token)).StatusCode);
    }

    [Fact]
    public async Task Ended_replaced_and_made_up_invitations_do_not_work()
    {
        var dana = api.As("dana");
        var client = api.As(NewPerson("late"));
        var first = await api.InviteAsync(dana, Seed.Northpine, "late@example.com", "finance");
        var second = await api.InviteAsync(dana, Seed.Northpine, "late@example.com", "finance");
        Assert.Equal(HttpStatusCode.Gone, (await Accept(client, first)).StatusCode);
        api.Clock.Ahead = TimeSpan.FromDays(8);
        try { Assert.Equal(HttpStatusCode.Gone, (await Accept(client, second)).StatusCode); }
        finally { api.Clock.Ahead = TimeSpan.Zero; }
        foreach (var bad in new[] { "", "x", $"{Seed.Northpine:N}.{new string('A', 43)}", $"{Seed.Redwood:N}.{second.Split('.')[1]}" })
            Assert.Equal(HttpStatusCode.Gone, (await Accept(client, bad)).StatusCode);
    }

    [Fact]
    public async Task Removing_a_person_works_at_once_and_old_access_does_not_return()
    {
        var client = await Join("leaver", "teamMember", null, Seed.StoreRefresh);
        Assert.Single(await AccessTests.Names(client, Org(Seed.Northpine, "/projects")));
        var id = await MembershipOf("leaver@example.com");
        Assert.Equal(HttpStatusCode.NoContent, (await api.As("dana").DeleteAsync(Org(Seed.Northpine, $"/people/{id}"))).StatusCode);
        // Same token, still in date.
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(Org(Seed.Northpine))).StatusCode);
        Assert.Empty(await AccessTests.Names(client, "/api/v1/me", "organizations"));

        var again = await api.InviteAsync(api.As("dana"), Seed.Northpine, "leaver@example.com", "teamMember");
        (await Accept(client, again)).EnsureSuccessStatusCode();
        Assert.Empty(await AccessTests.Names(client, Org(Seed.Northpine, "/projects")));
        Assert.Equal(id, await MembershipOf("leaver@example.com"));
    }

    [Fact]
    public async Task Admins_cannot_touch_owners_and_the_owner_cannot_remove_themselves()
    {
        var admin = await Join("admin", "admin");
        var dana = Org(Seed.Northpine, $"/people/{Seed.MembershipId("dana", Seed.Northpine)}");
        Assert.Equal(3, (await AccessTests.Names(admin, Org(Seed.Northpine, "/projects"))).Length);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.DeleteAsync(dana)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PatchAsJsonAsync(dana, new { role = "finance" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PatchAsJsonAsync(Org(Seed.Northpine, $"/people/{Seed.MembershipId("sam", Seed.Northpine)}"), new { role = "owner" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsJsonAsync(Org(Seed.Northpine, "/invitations"), new { email = "o@example.com", role = "owner" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.As("dana").DeleteAsync(dana)).StatusCode);
    }

    [Fact]
    public async Task Two_owners_removing_each_other_leaves_one()
    {
        var second = await Join("coowner", "owner");
        var secondId = await MembershipOf("coowner@example.com");
        await Task.WhenAll(
            api.As("dana").DeleteAsync(Org(Seed.Northpine, $"/people/{secondId}")),
            second.DeleteAsync(Org(Seed.Northpine, $"/people/{Seed.MembershipId("dana", Seed.Northpine)}")));
        await using var db = api.OwnerDb();
        var owners = await db.Memberships.Where(m => m.OrganizationId == Seed.Northpine && m.Role == Nodbill.Domain.Organizations.Role.Owner && m.RemovedAt == null).CountAsync();
        // Put Dana back for the other tests in this class.
        await db.Memberships.Where(m => m.Id == Seed.MembershipId("dana", Seed.Northpine)).ExecuteUpdateAsync(s => s.SetProperty(m => m.RemovedAt, (DateTimeOffset?)null));
        Assert.Equal(1, owners);
    }

    [Fact]
    public async Task Staff_can_work_for_two_agencies()
    {
        var client = await Join("both", "teamMember", null, Seed.LoyaltyApp);
        (await Accept(client, await api.InviteAsync(api.As("nina"), Seed.Redwood, "both@example.com", "manager", null, Seed.EmailCampaign))).EnsureSuccessStatusCode();
        Assert.Equal(["Loyalty app"], await AccessTests.Names(client, Org(Seed.Northpine, "/projects")));
        Assert.Equal(["Email campaign"], await AccessTests.Names(client, Org(Seed.Redwood, "/projects")));
    }

    [Fact]
    public async Task Invitations_cannot_reach_into_another_agency()
    {
        var nina = api.As("nina");
        foreach (var body in new object[]
        {
            new { email = "a@example.com", role = "teamMember", projectIds = new[] { Seed.StoreRefresh } },
            new { email = "a@example.com", role = "customerMember", customerId = Seed.HarborBooks },
            new { email = "a@example.com", role = "customerMember" },
            new { email = "not-an-email", role = "teamMember" },
        })
            Assert.Equal(HttpStatusCode.BadRequest, (await nina.PostAsJsonAsync(Org(Seed.Redwood, "/invitations"), body)).StatusCode);
        // Dana belongs to Northpine. Redwood must not be able to find that out.
        Assert.Equal(HttpStatusCode.Created, (await nina.PostAsJsonAsync(Org(Seed.Redwood, "/invitations"), new { email = "dana@northpine.example", role = "teamMember" })).StatusCode);
    }

    [Fact]
    public async Task The_secret_is_not_stored_and_changes_are_recorded()
    {
        var token = await api.InviteAsync(api.As("dana"), Seed.Northpine, "audit@example.com", "finance");
        await using var db = api.OwnerDb();
        var saved = await db.Invitations.SingleAsync(i => i.Email == "audit@example.com");
        Assert.NotEqual(Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlDecode(token.Split('.')[1]), saved.SecretHash);
        Assert.True(await db.AuditEvents.AnyAsync(a => a.Action == "invitation.sent" && a.SubjectId == saved.Id));
    }
}
