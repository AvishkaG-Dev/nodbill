using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nodbill.Application.Common;
using Nodbill.TestHost;
using Npgsql;
using static Nodbill.IntegrationTests.ApiFixture;

namespace Nodbill.IntegrationTests.Api;

/// <summary>NB-005.</summary>
public class InvoicingTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static readonly string Requests = Org(Seed.Northpine, "/requests");
    private static readonly object Invoice = new { number = "INV-208", date = "2027-02-12" };

    private static async Task<Guid> Id(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }
    private async Task<JsonElement> Get(string who, string path) => await api.As(who).GetFromJsonAsync<JsonElement>(path);
    private async Task<HttpStatusCode> Step(string path, string step, string who = "sam") => (await api.As(who).PostAsync($"{path}/{step}", null)).StatusCode;
    private async Task<HttpStatusCode> Record(string path, string who = "robin", object? invoice = null) => (await api.As(who).PutAsJsonAsync($"{path}/invoice", invoice ?? Invoice)).StatusCode;

    private async Task<Guid> NewProject(string currency = "USD", params string[] people)
    {
        var id = await Id(await api.As("dana").PostAsJsonAsync(Org(Seed.Northpine, "/projects"), new { customerId = Seed.HarborBooks, name = $"P {Guid.NewGuid():N}", currency, hourlyRate = 40, agreedPrice = 3200 }));
        if (people.Length == 0) people = ["chris", "sam", "robin", "alex"];
        (await api.As("dana").PostAsJsonAsync(Org(Seed.Northpine, $"/projects/{id}/people"), new { membershipIds = people.Select(p => Seed.MembershipId(p, Seed.Northpine)) })).EnsureSuccessStatusCode();
        return id;
    }

    private async Task<(string Path, Guid Quote)> Quoted(Guid projectId, decimal hours, string title = "Export orders", string currency = "USD")
    {
        var path = $"{Requests}/{await Id(await api.As("alex").PostAsJsonAsync(Requests, new { projectId, title }))}";
        (await api.As("chris").PutAsJsonAsync($"{path}/quote-draft", new { hours, addedWorkingDays = 0, included = "Work" })).EnsureSuccessStatusCode();
        var revision = (await Get("chris", $"{path}/quote-draft")).GetProperty("revision").GetGuid();
        return (path, await Id(await api.As("chris").PostAsJsonAsync($"{path}/quotes", new { revision, hourlyRate = 40, currency })));
    }

    private async Task<string> Approved(Guid projectId, decimal hours = 6, string title = "Export orders", string currency = "USD")
    {
        var (path, quote) = await Quoted(projectId, hours, title, currency);
        (await api.As("alex").PostAsJsonAsync($"{path}/decision", new { quoteId = quote, approve = true })).EnsureSuccessStatusCode();
        return path;
    }

    private async Task<string> Done(Guid projectId, decimal hours = 6, string title = "Export orders")
    {
        var path = await Approved(projectId, hours, title);
        Assert.Equal(HttpStatusCode.NoContent, await Step(path, "start"));
        Assert.Equal(HttpStatusCode.NoContent, await Step(path, "complete"));
        return path;
    }

    private async Task<(decimal Approved, decimal Done, decimal Invoiced, decimal Ready)> Totals(Guid projectId, string who = "robin")
    {
        var t = Assert.Single((await Get(who, Org(Seed.Northpine, $"/billing/totals?projectId={projectId}"))).EnumerateArray());
        Assert.Equal("USD", t.GetProperty("currency").GetString());
        return (t.GetProperty("approved").GetDecimal(), t.GetProperty("done").GetDecimal(), t.GetProperty("invoiced").GetDecimal(), t.GetProperty("readyToInvoice").GetDecimal());
    }

    [Fact]
    public async Task The_amounts_of_the_release_plan_are_reproduced()
    {
        var projectId = await NewProject();
        Assert.Equal(HttpStatusCode.NoContent, await Record(await Done(projectId, 3, "Staff picks"), invoice: new { number = "INV-201", date = "2027-01-29" }));
        Assert.Equal((120, 120, 120, 0), await Totals(projectId));

        var path = await Approved(projectId);
        Assert.Equal((360, 120, 120, 0), await Totals(projectId));
        await Step(path, "start");
        Assert.Equal((360, 120, 120, 0), await Totals(projectId));
        await Step(path, "complete");
        Assert.Equal((360, 360, 120, 240), await Totals(projectId));
        var ready = await Get("robin", path);
        Assert.Equal(("done", "ready", "Sam Lee"), (ready.GetProperty("status").GetString(), ready.GetProperty("billing").GetString(), ready.GetProperty("doneBy").GetString()));
        Assert.Equal(HttpStatusCode.NoContent, await Record(path));
        Assert.Equal((360, 360, 360, 0), await Totals(projectId));
        Assert.Equal((360, 360, 360, 0), await Totals(projectId, "chris"));
        Assert.Equal("INV-208", (await Get("dana", path)).GetProperty("invoiceNumber").GetString());
    }

    [Fact]
    public async Task Doing_a_step_many_times_at_once_counts_once()
    {
        var projectId = await NewProject();
        var path = await Approved(projectId);
        Assert.All(await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Step(path, "start"))), s => Assert.Equal(HttpStatusCode.NoContent, s));
        Assert.All(await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Step(path, "complete"))), s => Assert.Equal(HttpStatusCode.NoContent, s));
        Assert.Equal(HttpStatusCode.NoContent, await Step(path, "start")); // Too late. It stays done.
        Assert.All(await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Record(path))), s => Assert.Equal(HttpStatusCode.NoContent, s));
        Assert.Equal(HttpStatusCode.Conflict, await Record(path, invoice: new { number = "INV-999", date = "2027-02-12" }));
        Assert.Equal((240, 240, 240, 0), await Totals(projectId));

        await using var db = api.OwnerDb();
        foreach (var action in new[] { "work.started", "work.completed", "invoice.recorded" })
            Assert.Equal(1, await db.AuditEvents.CountAsync(a => a.Action == action && a.ProjectId == projectId));
    }

    [Fact]
    public async Task Each_step_needs_the_one_before()
    {
        var projectId = await NewProject();
        var (path, quote) = await Quoted(projectId, 6);
        Assert.Equal(HttpStatusCode.Conflict, await Step(path, "start"));
        Assert.Equal(HttpStatusCode.Conflict, await Step(path, "complete"));
        (await api.As("alex").PostAsJsonAsync($"{path}/decision", new { quoteId = quote, approve = true })).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, await Record(path));
        Assert.Equal(HttpStatusCode.Conflict, await Step(path, "complete"));
        Assert.Equal(HttpStatusCode.Conflict, await Step(path, "reopen", "chris"));
        await Step(path, "start");
        Assert.Equal(HttpStatusCode.Conflict, await Record(path));
        await Step(path, "complete");
        foreach (var wrong in new object[] { new { number = " ", date = "2027-02-12" }, new { number = new string('1', 51), date = "2027-02-12" }, new { number = "1", date = "2072-02-12" }, new { number = "1" } })
            Assert.Equal(HttpStatusCode.BadRequest, await Record(path, invoice: wrong));
    }

    [Fact]
    public async Task Invoiced_work_is_reopened_only_after_removing_the_record()
    {
        var projectId = await NewProject();
        var path = await Done(projectId);
        Assert.Equal(HttpStatusCode.Forbidden, await Step(path, "reopen", "sam"));
        await Record(path);
        Assert.Equal(HttpStatusCode.Conflict, await Step(path, "reopen", "chris"));
        Assert.Equal(HttpStatusCode.NoContent, (await api.As("robin").DeleteAsync($"{path}/invoice")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await api.As("robin").DeleteAsync($"{path}/invoice")).StatusCode);
        Assert.Equal((240, 240, 0, 240), await Totals(projectId));
        Assert.Equal(HttpStatusCode.NoContent, await Step(path, "reopen", "chris"));
        Assert.Equal((240, 0, 0, 0), await Totals(projectId));
        await Step(path, "complete");
        Assert.Equal(HttpStatusCode.NoContent, await Record(path, invoice: new { number = "INV-209", date = "2027-02-13" }));

        await using var db = api.OwnerDb();
        Assert.Equal(["INV-208; 2027-02-12"], await db.AuditEvents.Where(a => a.Action == "invoice.removed" && a.ProjectId == projectId).Select(a => a.Detail!).ToListAsync());
        Assert.Equal(2, await db.InvoiceRecords.CountAsync(i => i.Request.ProjectId == projectId));
    }

    [Fact]
    public async Task A_reopen_and_an_invoice_at_the_same_moment_cannot_both_win()
    {
        var projectId = await NewProject();
        for (var i = 0; i < 4; i++)
        {
            var path = await Done(projectId);
            var (reopen, record) = (Step(path, "reopen", "chris"), Record(path));
            await Task.WhenAll(reopen, record);
            Assert.Single(new[] { await reopen, await record }, HttpStatusCode.Conflict);
        }
    }

    [Theory]
    [InlineData("dana", 204, 204, 200), InlineData("chris", 204, 403, 200), InlineData("sam", 204, 403, 403), InlineData("robin", 403, 204, 200)]
    [InlineData("alex", 403, 403, 403), InlineData("jo", 404, 404, 403), InlineData("nina", 404, 404, 404)]
    public async Task Each_level_does_only_its_part(string who, int work, int money, int totals)
    {
        var projectId = await NewProject();
        var path = await Approved(projectId);
        Assert.Equal(work, (int)await Step(path, "start", who));
        await Step(path, "start");
        Assert.Equal(work, (int)await Step(path, "complete", who));
        await Step(path, "complete");
        Assert.Equal(money, (int)await Record(path, who));
        await Record(path);
        Assert.Equal(money, (int)(await api.As(who).DeleteAsync($"{path}/invoice")).StatusCode);
        Assert.Equal(totals, (int)(await api.As(who).GetAsync(Org(Seed.Northpine, $"/billing/totals?projectId={projectId}"))).StatusCode);
    }

    [Theory, InlineData("sam"), InlineData("alex")]
    public async Task People_without_invoices_see_only_that_the_work_is_done(string who)
    {
        var path = await Done(await NewProject());
        await Record(path);
        var request = await Get(who, path);
        Assert.Equal("done", request.GetProperty("status").GetString());
        foreach (var hidden in new[] { "billing", "invoiceNumber", "invoiceDate" }) Assert.Equal(JsonValueKind.Null, request.GetProperty(hidden).ValueKind);
    }

    [Fact]
    public async Task Totals_keep_currencies_and_projects_apart()
    {
        var (rupees, hidden) = (await NewProject("LKR"), await NewProject("USD", "chris", "sam", "alex"));
        await Approved(rupees, 2, currency: "LKR");
        await Done(hidden);
        // Robin is not on the second project, so its money is not in any total that Robin sees.
        var all = (await Get("robin", Org(Seed.Northpine, "/billing/totals"))).EnumerateArray().ToDictionary(t => t.GetProperty("currency").GetString()!, t => t.GetProperty("approved").GetDecimal());
        Assert.Equal(80, all["LKR"]);
        Assert.Empty((await Get("robin", Org(Seed.Northpine, $"/billing/totals?projectId={hidden}"))).EnumerateArray());
        Assert.Equal((240, 240, 0, 240), await Totals(hidden, "chris"));
    }

    [Fact]
    public async Task Finance_hears_about_finished_work_and_owners_when_there_is_no_finance()
    {
        var outbox = api.Services.GetRequiredService<OutboxProcessor>();
        var title = $"Mail {Guid.NewGuid():N}";
        await Done(await NewProject(), title: title);
        await Done(await NewProject("USD", "chris", "sam", "alex"), title: title);
        while (await outbox.RunAsync(default) > 0) { }
        var sent = api.Services.GetRequiredService<TestInbox>().Notifications.Where(n => n.Subject == $"Ready to invoice: CR-01, {title}").ToList();
        Assert.Equal(new[] { Person("dana").Email, Person("robin").Email }, sent.Select(n => n.To).Order());
        Assert.All(sent, n => Assert.Contains("USD 240.00", n.Body));
    }

    /// <summary>As if the API had forgotten every check.</summary>
    [Fact]
    public async Task The_database_refuses_an_invoice_by_the_wrong_person_or_for_unfinished_work()
    {
        var projectId = await NewProject();
        var (done, open) = ((await Done(projectId)).Split('/')[^1], (await Approved(projectId)).Split('/')[^1]);
        await using var db = api.OwnerDb();
        var ids = await db.Users.Where(u => u.DisplayName == "Chris Hale" || u.DisplayName == "Robin Shah").ToDictionaryAsync(u => u.DisplayName, u => u.Id);
        foreach (var (who, request, allowed) in new[] { ("Chris Hale", done, false), ("Robin Shah", open, false), ("Robin Shah", done, true) })
        {
            await using var connection = new NpgsqlConnection(api.AppConnection);
            await connection.OpenAsync();
            await using (var set = new NpgsqlCommand($"SELECT set_config('app.user_id', '{ids[who]}', false), set_config('app.org_id', '{Seed.Northpine}', false)", connection)) await set.ExecuteNonQueryAsync();
            await using var insert = new NpgsqlCommand($"""
                INSERT INTO invoice_records (id, organization_id, request_id, number, date, recorded_by_user_id, recorded_at)
                VALUES (gen_random_uuid(), '{Seed.Northpine}', '{request}', 'X', '2027-02-12', '{ids[who]}', now())
                """, connection);
            if (allowed) Assert.Equal(1, await insert.ExecuteNonQueryAsync());
            else Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, (await Assert.ThrowsAsync<PostgresException>(() => insert.ExecuteNonQueryAsync())).SqlState);
        }
    }
}
