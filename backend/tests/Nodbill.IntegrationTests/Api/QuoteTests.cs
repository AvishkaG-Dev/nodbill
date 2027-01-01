using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Nodbill.TestHost;
using static Nodbill.IntegrationTests.ApiFixture;

namespace Nodbill.IntegrationTests.Api;

/// <summary>NB-003.</summary>
public class QuoteTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static readonly string Requests = Org(Seed.Northpine, "/requests");

    /// <summary>A new request on a new project at USD 40.00, so tests do not change each other's rate.</summary>
    private async Task<(Guid Project, string Path)> Ask(decimal rate = 40)
    {
        var projectId = await Id(await api.As("dana").PostAsJsonAsync(Org(Seed.Northpine, "/projects"), Project(rate)));
        string[] people = ["chris", "sam", "robin", "alex"];
        (await api.As("dana").PostAsJsonAsync(Org(Seed.Northpine, $"/projects/{projectId}/people"), new { membershipIds = people.Select(p => Seed.MembershipId(p, Seed.Northpine)) })).EnsureSuccessStatusCode();
        return (projectId, $"{Requests}/{await Id(await api.As("alex").PostAsJsonAsync(Requests, new { projectId, title = "Export orders to Excel" }))}");
    }

    private static object Project(decimal rate, string? name = null) => new { customerId = Seed.HarborBooks, name = name ?? $"P {Guid.NewGuid():N}", currency = "USD", hourlyRate = rate };
    private static object Draft(decimal hours = 6, int days = 1, string included = "An Excel file of filtered orders") => new { hours, addedWorkingDays = days, included, notIncluded = "Scheduled exports" };

    private static async Task<Guid> Id(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task Save(string path, object draft) => Assert.Equal(HttpStatusCode.NoContent, (await api.As("chris").PutAsJsonAsync($"{path}/quote-draft", draft)).StatusCode);
    private async Task<JsonElement> Get(string who, string path) => await api.As(who).GetFromJsonAsync<JsonElement>(path);
    private async Task<object> Preview(string path)
    {
        var draft = await Get("chris", $"{path}/quote-draft");
        return new { revision = draft.GetProperty("revision").GetGuid(), hourlyRate = draft.GetProperty("hourlyRate").GetDecimal(), currency = draft.GetProperty("currency").GetString() };
    }
    private Task<HttpResponseMessage> Send(string path, object preview, string who = "chris") => api.As(who).PostAsJsonAsync($"{path}/quotes", preview);

    [Fact]
    public async Task Six_hours_at_forty_is_sent_as_240()
    {
        var (_, path) = await Ask();
        await Save(path, Draft());
        Assert.Equal("estimating", (await Get("alex", path)).GetProperty("status").GetString());
        var draft = await Get("chris", $"{path}/quote-draft");
        Assert.Equal((240m, 1, "Alex Morgan"), (draft.GetProperty("total").GetDecimal(), draft.GetProperty("nextVersion").GetInt32(), draft.GetProperty("approvers")[0].GetString()));

        var id = await Id(await Send(path, await Preview(path)));
        var quote = Assert.Single((await Get("alex", $"{path}/quotes")).EnumerateArray());
        Assert.Equal((id, 1, 6m, 40m, 240m, 1, "USD"), (quote.GetProperty("id").GetGuid(), quote.GetProperty("version").GetInt32(), quote.GetProperty("hours").GetDecimal(), quote.GetProperty("hourlyRate").GetDecimal(),
            quote.GetProperty("total").GetDecimal(), quote.GetProperty("addedWorkingDays").GetInt32(), quote.GetProperty("currency").GetString()));
        Assert.Equal("awaitingDecision", (await Get("alex", path)).GetProperty("status").GetString());

        await using var db = api.OwnerDb();
        Assert.Equal("version 1; 6.00 hours at USD 40.00; total 240.00; added working days: 1", await db.AuditEvents.Where(a => a.SubjectId == id).Select(a => a.Detail).SingleAsync());
    }

    [Fact]
    public async Task A_new_rate_and_a_new_version_leave_the_old_one_alone()
    {
        var (project, path) = await Ask();
        await Save(path, Draft());
        await Id(await Send(path, await Preview(path)));
        Assert.Equal(HttpStatusCode.NoContent, (await api.As("dana").PutAsJsonAsync(Org(Seed.Northpine, $"/projects/{project}"), Project(50, "New rate"))).StatusCode);
        Assert.Equal(240m, (await Get("alex", $"{path}/quotes"))[0].GetProperty("total").GetDecimal());

        // The next draft starts from the last version, at the new rate. The sent quote still waits for a decision.
        Assert.Equal(300m, (await Get("chris", $"{path}/quote-draft")).GetProperty("total").GetDecimal());
        await Save(path, Draft(hours: 8));
        Assert.Equal("awaitingDecision", (await Get("alex", path)).GetProperty("status").GetString());
        await Id(await Send(path, await Preview(path)));
        var quotes = (await Get("alex", $"{path}/quotes")).EnumerateArray().Select(q => (q.GetProperty("version").GetInt32(), q.GetProperty("total").GetDecimal()));
        Assert.Equal([(2, 400m), (1, 240m)], quotes);
        Assert.Contains((await Get("alex", Requests)).EnumerateArray(), r => path.EndsWith(r.GetProperty("id").GetString()!, StringComparison.Ordinal) && r.GetProperty("amount").GetDecimal() == 400m);
    }

    [Fact]
    public async Task Only_what_was_previewed_is_sent_and_only_once()
    {
        var (project, path) = await Ask();
        await Save(path, Draft());
        var preview = await Preview(path);
        await Save(path, Draft(hours: 60));
        Assert.Equal(HttpStatusCode.Conflict, (await Send(path, preview)).StatusCode);

        preview = await Preview(path);
        (await api.As("dana").PutAsJsonAsync(Org(Seed.Northpine, $"/projects/{project}"), Project(41, $"P {project:N}"))).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await Send(path, preview)).StatusCode);
        Assert.Empty((await Get("alex", $"{path}/quotes")).EnumerateArray());

        preview = await Preview(path);
        var answers = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Send(path, preview)));
        Assert.Single(answers, a => a.StatusCode == HttpStatusCode.Created);
        Assert.Equal(3, answers.Count(a => a.StatusCode == HttpStatusCode.Conflict));
        Assert.Single((await Get("alex", $"{path}/quotes")).EnumerateArray());
    }

    [Theory, InlineData("sam", HttpStatusCode.Forbidden), InlineData("robin", HttpStatusCode.Forbidden), InlineData("alex", HttpStatusCode.Forbidden), InlineData("jo", HttpStatusCode.NotFound), InlineData("nina", HttpStatusCode.NotFound)]
    public async Task Others_cannot_read_write_or_send_a_draft(string who, HttpStatusCode expected)
    {
        var (_, path) = await Ask();
        await Save(path, Draft(included: "Secret plan"));
        var preview = await Preview(path);
        Assert.Equal(expected, (await api.As(who).GetAsync($"{path}/quote-draft")).StatusCode);
        Assert.Equal(expected, (await api.As(who).PutAsJsonAsync($"{path}/quote-draft", Draft())).StatusCode);
        Assert.Equal(expected, (await Send(path, preview, who)).StatusCode);
        if (expected == HttpStatusCode.NotFound) Assert.Equal(expected, (await api.As(who).GetAsync($"{path}/quotes")).StatusCode);
        else Assert.DoesNotContain("Secret plan", await api.As(who).GetStringAsync($"{path}/quotes") + await api.As(who).GetStringAsync(path));
    }

    [Theory, InlineData("sam", false), InlineData("robin", true), InlineData("alex", true)]
    public async Task Team_members_see_the_work_but_not_the_price(string who, bool seesPrice)
    {
        var (_, path) = await Ask();
        await Save(path, Draft());
        await Id(await Send(path, await Preview(path)));
        var quote = (await Get(who, $"{path}/quotes"))[0];
        Assert.Equal(6m, quote.GetProperty("hours").GetDecimal());
        var request = (await Get(who, Requests)).EnumerateArray().First(r => path.EndsWith(r.GetProperty("id").GetString()!, StringComparison.Ordinal));
        foreach (var value in new[] { quote.GetProperty("total"), quote.GetProperty("hourlyRate"), request.GetProperty("amount") })
            Assert.Equal(seesPrice, value.ValueKind != JsonValueKind.Null);
    }

    public static TheoryData<object> WrongDrafts => new(Draft(hours: 0), Draft(hours: -6), Draft(hours: 6.001m), Draft(hours: 10_001), Draft(days: -1), Draft(days: 366), Draft(included: " "));

    [Theory, MemberData(nameof(WrongDrafts), DisableDiscoveryEnumeration = true)]
    public async Task Wrong_values_are_refused(object draft)
    {
        var (_, path) = await Ask();
        Assert.Equal(HttpStatusCode.BadRequest, (await api.As("chris").PutAsJsonAsync($"{path}/quote-draft", draft)).StatusCode);
        Assert.Equal("submitted", (await Get("alex", path)).GetProperty("status").GetString());
    }

    [Theory, InlineData("0", "6"), InlineData("0.1", "0.01"), InlineData("99999999", "6")]
    public async Task A_total_of_nothing_or_too_much_cannot_be_sent(string rate, string hours)
    {
        var (_, path) = await Ask(decimal.Parse(rate, System.Globalization.CultureInfo.InvariantCulture));
        await Save(path, Draft(decimal.Parse(hours, System.Globalization.CultureInfo.InvariantCulture)));
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(path, await Preview(path))).StatusCode);
    }
}
