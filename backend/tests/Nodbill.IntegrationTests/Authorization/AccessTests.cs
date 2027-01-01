using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Nodbill.TestHost;
using static Nodbill.IntegrationTests.ApiFixture;

namespace Nodbill.IntegrationTests.Authorization;

/// <summary>The first acceptance test in release plan v3, and the rules around it.</summary>
public class AccessTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task Alex_signs_in_once_and_has_two_organizations_and_kim_has_none()
    {
        Assert.Equal(["Northpine Agency", "Redwood Digital"], await Names(api.As("alex"), "/api/v1/me", "organizations"));
        Assert.Equal(["Northpine Agency"], await Names(api.As("dana"), "/api/v1/me", "organizations"));
        Assert.Empty(await Names(api.As("kim"), "/api/v1/me", "organizations"));
        Assert.Equal(["Store refresh", "Loyalty app"], await Names(api.As("alex"), Org(Seed.Northpine, "/projects")));
        Assert.Equal(["Email campaign"], await Names(api.As("alex"), Org(Seed.Redwood, "/projects")));
    }

    [Fact]
    public async Task An_organization_is_hidden_from_everyone_outside_it()
    {
        foreach (var path in new[] { "", "/projects", $"/projects/{Seed.StoreRefresh}", "/people", "/customers", "/invitations" })
        {
            var hidden = await api.As("nina").GetAsync(Org(Seed.Northpine, path));
            var missing = await api.As("nina").GetAsync(Org(Guid.NewGuid(), path));
            Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
            Assert.Equal(await Body(missing), await Body(hidden));
        }
        // The right project in the wrong organization.
        Assert.Equal(HttpStatusCode.NotFound, (await api.As("alex").GetAsync(Org(Seed.Redwood, $"/projects/{Seed.StoreRefresh}"))).StatusCode);
    }

    [Fact]
    public async Task Jo_cannot_discover_booking_site_until_added_and_loses_it_at_once()
    {
        var jo = api.As("jo"); // One client, so one token for the whole test.
        var dana = api.As("dana");
        var booking = Org(Seed.Northpine, $"/projects/{Seed.BookingSite}");

        Assert.Equal(["Store refresh", "Loyalty app"], await Names(jo, Org(Seed.Northpine, "/projects")));
        Assert.Equal(2, (await jo.GetFromJsonAsync<JsonElement>(Org(Seed.Northpine))).GetProperty("projectCount").GetInt32());
        foreach (var path in new[] { "", "/people", "/candidates" })
            Assert.Equal(await Body(await jo.GetAsync(Org(Seed.Northpine, $"/projects/{Guid.NewGuid()}{path}"))), await Body(await jo.GetAsync(booking + path)));

        var added = await dana.PostAsJsonAsync(booking + "/people", new { membershipIds = new[] { Seed.MembershipId("jo", Seed.Northpine) } });
        Assert.Equal(HttpStatusCode.NoContent, added.StatusCode);
        Assert.Equal(["Store refresh", "Loyalty app", "Booking site"], await Names(jo, Org(Seed.Northpine, "/projects")));

        var removed = await dana.DeleteAsync(booking + "/people/" + Seed.MembershipId("jo", Seed.Northpine));
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await jo.GetAsync(booking)).StatusCode);
        Assert.Equal(["Store refresh", "Loyalty app"], await Names(jo, Org(Seed.Northpine, "/projects")));
    }

    [Theory, InlineData("sam"), InlineData("robin"), InlineData("alex")]
    public async Task Others_cannot_manage_people(string who)
    {
        var client = api.As(who);
        var people = Org(Seed.Northpine, $"/projects/{Seed.StoreRefresh}/people");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(people, new { membershipIds = new[] { Seed.MembershipId("jo", Seed.Northpine) } })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync($"{people}/{Seed.MembershipId("jo", Seed.Northpine)}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Org(Seed.Northpine, "/people"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(Org(Seed.Northpine, "/invitations"), new { email = "x@example.com", role = "teamMember" })).StatusCode);
    }

    [Fact]
    public async Task Customers_never_see_the_team_list() =>
        Assert.Equal(HttpStatusCode.NotFound, (await api.As("alex").GetAsync(Org(Seed.Northpine, $"/projects/{Seed.StoreRefresh}/people"))).StatusCode);

    [Fact]
    public async Task A_customer_cannot_be_added_to_another_customers_project()
    {
        var response = await api.As("chris").PostAsJsonAsync(Org(Seed.Northpine, $"/projects/{Seed.BookingSite}/people"), new { membershipIds = new[] { Seed.MembershipId("alex", Seed.Northpine) } });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("Alex Morgan", await Names(api.As("chris"), Org(Seed.Northpine, $"/projects/{Seed.BookingSite}/candidates")));
    }

    internal static async Task<string[]> Names(HttpClient client, string url, string? list = null)
    {
        var json = await client.GetFromJsonAsync<JsonElement>(url);
        return [.. (list is null ? json : json.GetProperty(list)).EnumerateArray().Select(x => x.GetProperty("name").GetString()!)];
    }

    /// <summary>The answer without its trace ID, which is different every time.</summary>
    private static async Task<string> Body(HttpResponseMessage response)
    {
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (int)response.StatusCode + string.Join('|', json.EnumerateObject().Where(p => p.Name != "traceId").Select(p => p.ToString()));
    }
}
