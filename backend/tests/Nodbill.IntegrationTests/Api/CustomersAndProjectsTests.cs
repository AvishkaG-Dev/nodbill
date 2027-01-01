using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Nodbill.TestHost;
using static Nodbill.IntegrationTests.ApiFixture;

namespace Nodbill.IntegrationTests.Api;

/// <summary>NB-008.</summary>
public class CustomersAndProjectsTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static readonly string Customers = Org(Seed.Northpine, "/customers"), Projects = Org(Seed.Northpine, "/projects");

    private static object Project(Guid? customerId = null, string? name = null, string currency = "USD", decimal rate = 40, decimal? price = 3200, string? start = "2027-01-18", string? due = "2027-02-26", decimal? hours = 80, bool share = false) =>
        new { customerId = customerId ?? Seed.HarborBooks, name = name ?? $"Project {Guid.NewGuid():N}", currency, hourlyRate = rate, agreedPrice = price, startDate = start, dueDate = due, plannedHours = hours, shareHours = share, agreedScope = "Two pages." };

    private static async Task<Guid> Id(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task<JsonElement> Get(HttpClient client, string path) => await client.GetFromJsonAsync<JsonElement>(path);

    [Fact]
    public async Task An_owner_adds_and_changes_a_customer()
    {
        var dana = api.As("dana");
        var id = await Id(await dana.PostAsJsonAsync(Customers, new { name = "  Orchard Cafe ", contactName = "Nina Rowe", contactEmail = "Nina@OrchardCafe.example" }));
        var saved = await Get(dana, $"{Customers}/{id}");
        Assert.Equal(("Orchard Cafe", "nina@orchardcafe.example", 0), (saved.GetProperty("name").GetString(), saved.GetProperty("contactEmail").GetString(), saved.GetProperty("projects").GetArrayLength()));

        Assert.Equal(HttpStatusCode.NoContent, (await dana.PutAsJsonAsync($"{Customers}/{id}", new { name = "Orchard Kitchen" })).StatusCode);
        saved = await Get(dana, $"{Customers}/{id}");
        Assert.Equal(("Orchard Kitchen", JsonValueKind.Null), (saved.GetProperty("name").GetString(), saved.GetProperty("contactName").ValueKind));
        await using var db = api.OwnerDb();
        Assert.Equal(["customer.added", "customer.changed"], await db.AuditEvents.Where(a => a.SubjectId == id).OrderBy(a => a.Id).Select(a => a.Action).ToListAsync());
    }

    [Fact]
    public async Task A_name_is_used_once_in_each_organization()
    {
        Assert.Equal(HttpStatusCode.Conflict, (await api.As("dana").PostAsJsonAsync(Customers, new { name = "harbor books" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await api.As("dana").PutAsJsonAsync($"{Customers}/{Seed.GreenFernCafe}", new { name = "Harbor Books" })).StatusCode);
        await Id(await api.As("nina").PostAsJsonAsync(Org(Seed.Redwood, "/customers"), new { name = "Green Fern Cafe" }));

        var twice = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => api.As("dana").PostAsJsonAsync(Customers, new { name = "Pressed Twice" })));
        Assert.Single(twice, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(3, twice.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Theory, InlineData(""), InlineData("long"), InlineData("Fine", "not an email")]
    public async Task Wrong_customer_values_are_refused(string name, string? email = null) => Assert.Equal(HttpStatusCode.BadRequest,
        (await api.As("dana").PostAsJsonAsync(Customers, new { name = name == "long" ? new string('x', 201) : name, contactEmail = email })).StatusCode);

    [Fact]
    public async Task An_owner_creates_and_changes_a_project()
    {
        var dana = api.As("dana");
        var id = await Id(await dana.PostAsJsonAsync(Projects, Project(name: "Winter sale", rate: 42.50m)));
        var saved = await Get(dana, $"{Projects}/{id}");
        Assert.Equal(("Winter sale", "Harbor Books", 42.50m, 3200m, "2027-01-18", true), (saved.GetProperty("name").GetString(), saved.GetProperty("customerName").GetString(),
            saved.GetProperty("hourlyRate").GetDecimal(), saved.GetProperty("agreedPrice").GetDecimal(), saved.GetProperty("startDate").GetString(), saved.GetProperty("canChange").GetBoolean()));

        Assert.Equal(HttpStatusCode.Conflict, (await dana.PostAsJsonAsync(Projects, Project(name: "winter SALE"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await dana.PutAsJsonAsync($"{Projects}/{id}", Project(name: "Spring sale", price: null))).StatusCode);
        saved = await Get(dana, $"{Projects}/{id}");
        Assert.Equal(("Spring sale", JsonValueKind.Null), (saved.GetProperty("name").GetString(), saved.GetProperty("agreedPrice").ValueKind));
        Assert.Equal(HttpStatusCode.BadRequest, (await dana.PutAsJsonAsync($"{Projects}/{id}", Project(Seed.GreenFernCafe))).StatusCode);
        await using var db = api.OwnerDb();
        var history = await db.AuditEvents.Where(x => x.SubjectId == id).OrderBy(x => x.Id).ToListAsync();
        Assert.Equal(["project.created", "project.changed"], history.Select(x => x.Action));
        Assert.Contains("agreed price: 3200.00", history[0].Detail);
        Assert.Equal("hourly rate: 42.50 to 40.00; agreed price: 3200.00 to none", history[1].Detail);
    }

    public static TheoryData<object> WrongProjects => new(
        Project(name: " "), Project(currency: "XXX"), Project(currency: "usd"), Project(rate: -1), Project(rate: 40.001m), Project(price: -0.01m), Project(price: 100_000_000m),
        Project(hours: -1), Project(start: "2027-03-01", due: "2027-02-01"), Project(Guid.NewGuid()), Project(Seed.RedwoodHarborBooks));

    [Theory, MemberData(nameof(WrongProjects), DisableDiscoveryEnumeration = true)]
    public async Task Wrong_project_values_save_nothing(object project)
    {
        await using var db = api.OwnerDb();
        var before = await db.Projects.CountAsync(p => p.CustomerId == Seed.RedwoodHarborBooks || p.Name == " ");
        Assert.Equal(HttpStatusCode.BadRequest, (await api.As("dana").PostAsJsonAsync(Projects, project)).StatusCode);
        Assert.Equal(before, await db.Projects.CountAsync(p => p.CustomerId == Seed.RedwoodHarborBooks || p.Name == " "));
    }

    [Fact]
    public async Task A_manager_opens_their_own_project_and_other_managers_do_not_see_it()
    {
        var chris = api.As("chris");
        var id = await Id(await chris.PostAsJsonAsync(Projects, Project(name: "Chris only")));
        Assert.Equal(HttpStatusCode.OK, (await chris.GetAsync($"{Projects}/{id}")).StatusCode);

        // Jo becomes a manager for this test, and is on two of the projects.
        var jo = Org(Seed.Northpine, $"/people/{Seed.MembershipId("jo", Seed.Northpine)}");
        Assert.Equal(HttpStatusCode.NoContent, (await api.As("dana").PatchAsJsonAsync(jo, new { role = "manager" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.As("jo").GetAsync($"{Projects}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.As("jo").PutAsJsonAsync($"{Projects}/{id}", Project(name: "Mine now"))).StatusCode);
        foreach (var path in new[] { Customers, $"{Customers}/{Seed.HarborBooks}", $"{Customers}/{Seed.GreenFernCafe}" })
        {
            var body = await api.As("jo").GetStringAsync(path);
            Assert.DoesNotContain("Chris only", body);
            Assert.DoesNotContain("Booking site", body);
        }
        // The same name is free for Jo. Saying "already used" would reveal the hidden project.
        await Id(await api.As("jo").PostAsJsonAsync(Projects, Project(name: "Chris only")));
        Assert.Equal(HttpStatusCode.NoContent, (await api.As("dana").PatchAsJsonAsync(jo, new { role = "teamMember" })).StatusCode);
    }

    [Theory, InlineData("sam"), InlineData("robin"), InlineData("alex")]
    public async Task Others_cannot_add_or_change(string who)
    {
        var person = api.As(who);
        Assert.Equal(HttpStatusCode.Forbidden, (await person.GetAsync(Customers)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await person.GetAsync($"{Customers}/{Seed.HarborBooks}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await person.PostAsJsonAsync(Customers, new { name = "Mine" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await person.PutAsJsonAsync($"{Customers}/{Seed.HarborBooks}", new { name = "Mine" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await person.PostAsJsonAsync(Projects, Project())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await person.PutAsJsonAsync($"{Projects}/{Seed.StoreRefresh}", Project())).StatusCode);
    }

    [Fact]
    public async Task Another_organizations_records_look_missing()
    {
        var dana = api.As("dana");
        Assert.Equal(HttpStatusCode.NotFound, (await dana.GetAsync($"{Customers}/{Seed.RedwoodHarborBooks}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await dana.PutAsJsonAsync($"{Customers}/{Seed.RedwoodHarborBooks}", new { name = "Taken" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await dana.PutAsJsonAsync($"{Projects}/{Seed.EmailCampaign}", Project())).StatusCode);
    }

    [Theory]
    [InlineData("dana", true, true, true)]
    [InlineData("chris", true, true, true)]
    [InlineData("robin", true, true, true)]
    [InlineData("sam", false, false, true)]
    [InlineData("alex", false, true, false)]
    public async Task Money_and_hours_go_only_to_people_who_may_see_them(string who, bool rate, bool price, bool hours)
    {
        var project = await Get(api.As(who), $"{Projects}/{Seed.StoreRefresh}");
        bool Has(string name) => project.GetProperty(name).ValueKind != JsonValueKind.Null;
        Assert.Equal((rate, price, hours), (Has("hourlyRate"), Has("agreedPrice"), Has("plannedHours")));
    }

    [Fact]
    public async Task Sharing_hours_shows_them_to_the_customer()
    {
        var change = Project(name: "Loyalty app", share: true);
        Assert.Equal(HttpStatusCode.NoContent, (await api.As("dana").PutAsJsonAsync($"{Projects}/{Seed.LoyaltyApp}", change)).StatusCode);
        Assert.Equal(80m, (await Get(api.As("alex"), $"{Projects}/{Seed.LoyaltyApp}")).GetProperty("plannedHours").GetDecimal());
    }
}
