using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nodbill.Domain.Requests;
using Nodbill.TestHost;
using Npgsql;
using static Nodbill.IntegrationTests.ApiFixture;

namespace Nodbill.IntegrationTests.Api;

/// <summary>NB-002.</summary>
public class RequestTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static readonly string Requests = Org(Seed.Northpine, "/requests");

    private static async Task<Guid> Id(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<Guid> Ask(string who, Guid? projectId = null, string title = "Export orders to Excel", string? source = null) =>
        await Id(await api.As(who).PostAsJsonAsync(Requests, new { projectId = projectId ?? Seed.StoreRefresh, title, details = "Only the filtered ones.", source }));

    private Task<HttpResponseMessage> Upload(string who, Guid requestId, string name = "orders.csv", byte[]? content = null)
    {
        var part = new ByteArrayContent(content ?? "a,b"u8.ToArray());
        part.Headers.ContentType = new("text/html"); // A lie. The API must not repeat it.
        return api.As(who).PostAsync($"{Requests}/{requestId}/files", new MultipartFormDataContent { { part, "file", name } });
    }

    private async Task<HttpStatusCode> Status(string who, string path) => (await api.As(who).GetAsync(path)).StatusCode;
    private int StoredFiles => api.Services.GetRequiredService<TestFiles>().Count;

    [Fact]
    public async Task A_customer_asks_and_the_manager_sees_the_request_and_file()
    {
        var id = await Ask("alex", source: "phone");
        var fileId = await Id(await Upload("alex", id));

        var chris = api.As("chris");
        Assert.Contains((await chris.GetFromJsonAsync<JsonElement>(Requests)).EnumerateArray(), r => r.GetProperty("id").GetGuid() == id);
        var request = await chris.GetFromJsonAsync<JsonElement>($"{Requests}/{id}");
        Assert.Equal(("Export orders to Excel", "submitted", "Alex Morgan", "Harbor Books", JsonValueKind.Null), (request.GetProperty("title").GetString(), request.GetProperty("status").GetString(),
            request.GetProperty("createdBy").GetString(), request.GetProperty("customerName").GetString(), request.GetProperty("source").ValueKind));
        var file = Assert.Single(request.GetProperty("files").EnumerateArray());
        Assert.Equal(("orders.csv", 3, true), (file.GetProperty("name").GetString(), file.GetProperty("size").GetInt32(), file.GetProperty("customerCanSee").GetBoolean()));

        var download = await chris.GetAsync($"{Requests}/{id}/files/{fileId}");
        Assert.Equal("a,b", await download.Content.ReadAsStringAsync());
        Assert.Equal(("text/csv", "attachment", "orders.csv"), (download.Content.Headers.ContentType?.MediaType, download.Content.Headers.ContentDisposition?.DispositionType, download.Content.Headers.ContentDisposition?.FileName));
        Assert.Equal("nosniff", download.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.True(download.Headers.CacheControl!.NoStore);

        await using var db = api.OwnerDb();
        Assert.Equal(["request.submitted", "request.file_added"], await db.AuditEvents.Where(a => a.SubjectId == id || a.SubjectId == fileId).OrderBy(a => a.Id).Select(a => a.Action).ToListAsync());
    }

    [Fact]
    public async Task People_outside_the_project_find_nothing()
    {
        var id = await Ask("chris", Seed.BookingSite, "Booking reminders", "whatsApp");
        var file = $"{Requests}/{id}/files/{await Id(await Upload("chris", id))}";
        // Jo is not on Booking site. Alex belongs to another customer. Nina owns another organization.
        foreach (var who in new[] { "jo", "alex", "nina" })
        {
            Assert.Equal(HttpStatusCode.NotFound, await Status(who, $"{Requests}/{id}"));
            Assert.Equal(HttpStatusCode.NotFound, await Status(who, file));
            Assert.Equal(HttpStatusCode.NotFound, (await Upload(who, id)).StatusCode);
        }
        Assert.DoesNotContain("Booking reminders", await api.As("jo").GetStringAsync(Requests));
        Assert.Equal("[]", await api.As("alex").GetStringAsync($"{Requests}?projectId={Seed.BookingSite}"));
        // The right file under the wrong organization or the wrong request.
        Assert.Equal(HttpStatusCode.NotFound, await Status("nina", file.Replace(Seed.Northpine.ToString(), Seed.Redwood.ToString())));
        Assert.Equal(HttpStatusCode.NotFound, await Status("dana", file.Replace(id.ToString(), (await Ask("alex")).ToString())));
        Assert.Equal(HttpStatusCode.NotFound, (await api.As("alex").PostAsJsonAsync(Requests, new { projectId = Seed.BookingSite, title = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.As("dana").PostAsJsonAsync(Requests, new { projectId = Seed.EmailCampaign, title = "x" })).StatusCode);
    }

    [Fact]
    public async Task The_customer_never_finds_a_team_file()
    {
        var id = await Ask("alex");
        var file = $"{Requests}/{id}/files/{await Id(await Upload("chris", id, "internal-costs.xlsx"))}";
        Assert.DoesNotContain("internal-costs", await api.As("alex").GetStringAsync($"{Requests}/{id}"));
        Assert.Equal(HttpStatusCode.NotFound, await Status("alex", file));
        foreach (var who in new[] { "dana", "sam", "robin" }) Assert.Equal(HttpStatusCode.OK, await Status(who, file));
    }

    [Fact]
    public async Task A_removed_person_loses_the_file_at_once()
    {
        var id = await Ask("alex", Seed.LoyaltyApp);
        var file = $"{Requests}/{id}/files/{await Id(await Upload("alex", id))}";
        Assert.Equal(HttpStatusCode.OK, await Status("jo", file));
        (await api.As("dana").DeleteAsync(Org(Seed.Northpine, $"/projects/{Seed.LoyaltyApp}/people/{Seed.MembershipId("jo", Seed.Northpine)}"))).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.NotFound, await Status("jo", file));
    }

    [Theory, InlineData("sam"), InlineData("robin")]
    public async Task Team_members_and_finance_only_read(string who)
    {
        var id = await Ask("alex");
        Assert.Equal(HttpStatusCode.OK, await Status(who, $"{Requests}/{id}"));
        Assert.Equal(HttpStatusCode.Forbidden, (await api.As(who).PostAsJsonAsync(Requests, new { projectId = Seed.StoreRefresh, title = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Upload(who, id)).StatusCode);
    }

    [Fact]
    public async Task Wrong_files_leave_nothing_behind()
    {
        var id = await Ask("alex");
        var before = StoredFiles;
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload("alex", id, "page.html")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload("alex", id, content: [])).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Upload("alex", id, content: new byte[FileRules.MaxBytes + 1])).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await api.As("alex").PostAsync($"{Requests}/{id}/files", new MultipartFormDataContent { { new StringContent("x"), "other" } })).StatusCode);
        Assert.Equal(before, StoredFiles);

        for (var i = 0; i < FileRules.MaxPerRequest - 1; i++) await Id(await Upload("alex", id));
        // Two at once for the last place.
        var last = await Task.WhenAll(Upload("alex", id), Upload("alex", id));
        Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], last.Select(r => r.StatusCode).Order());
        Assert.Equal(before + FileRules.MaxPerRequest, StoredFiles);
    }

    [Theory, InlineData(""), InlineData("long")]
    public async Task A_request_needs_a_short_title(string title) => Assert.Equal(HttpStatusCode.BadRequest,
        (await api.As("alex").PostAsJsonAsync(Requests, new { projectId = Seed.StoreRefresh, title = title == "long" ? new string('x', 201) : title })).StatusCode);

    /// <summary>Asks PostgreSQL directly with the API's role, as if the API had forgotten every check.</summary>
    [Fact]
    public async Task The_database_repeats_the_rules()
    {
        var id = await Ask("alex");
        await Id(await Upload("alex", id));
        await Id(await Upload("chris", id, "team.pdf"));
        Assert.Equal(2, await Count("sam"));
        Assert.Equal(1, await Count("alex"));
        Assert.Equal(0, await Count("nina"));

        async Task<long> Count(string who)
        {
            await using var db = api.OwnerDb();
            var email = Person(who).Email;
            var userId = await db.Users.Where(u => u.Email == email).Select(u => u.Id).SingleAsync();
            await using var connection = new NpgsqlConnection(api.AppConnection);
            await connection.OpenAsync();
            await using (var set = new NpgsqlCommand("SELECT set_config('app.user_id', $1, false), set_config('app.org_id', $2, false)", connection)
                { Parameters = { new() { Value = userId.ToString() }, new() { Value = Seed.Northpine.ToString() } } }) await set.ExecuteNonQueryAsync();
            await using var command = new NpgsqlCommand("SELECT count(*) FROM request_files WHERE request_id = $1", connection) { Parameters = { new() { Value = id } } };
            return (long)(await command.ExecuteScalarAsync())!;
        }
    }
}
