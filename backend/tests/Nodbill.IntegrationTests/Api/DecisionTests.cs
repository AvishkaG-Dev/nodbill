using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nodbill.Application.Common;
using Nodbill.Domain.Common;
using Nodbill.TestHost;
using Npgsql;
using static Nodbill.IntegrationTests.ApiFixture;

namespace Nodbill.IntegrationTests.Api;

/// <summary>NB-004.</summary>
public class DecisionTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static readonly string Requests = Org(Seed.Northpine, "/requests");
    private TestInbox Inbox => api.Services.GetRequiredService<TestInbox>();

    private static async Task<Guid> Id(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private async Task<Guid> NewProject(string? due = "2027-02-26")
    {
        var id = await Id(await api.As("dana").PostAsJsonAsync(Org(Seed.Northpine, "/projects"), new { customerId = Seed.HarborBooks, name = $"P {Guid.NewGuid():N}", currency = "USD", hourlyRate = 40, agreedPrice = 3200, dueDate = due }));
        string[] people = ["chris", "sam", "robin", "alex"];
        (await api.As("dana").PostAsJsonAsync(Org(Seed.Northpine, $"/projects/{id}/people"), new { membershipIds = people.Select(p => Seed.MembershipId(p, Seed.Northpine)) })).EnsureSuccessStatusCode();
        return id;
    }

    private async Task<(string Path, Guid Quote)> Quoted(Guid projectId, string title = "Export orders to Excel")
    {
        var path = $"{Requests}/{await Id(await api.As("alex").PostAsJsonAsync(Requests, new { projectId, title }))}";
        return (path, await Quote(path));
    }

    private async Task<Guid> Quote(string path, decimal hours = 6)
    {
        (await api.As("chris").PutAsJsonAsync($"{path}/quote-draft", new { hours, addedWorkingDays = 1, included = "An Excel file" })).EnsureSuccessStatusCode();
        return await Id(await Send(path));
    }

    private async Task<HttpResponseMessage> Send(string path)
    {
        var draft = await Get("chris", $"{path}/quote-draft");
        return await api.As("chris").PostAsJsonAsync($"{path}/quotes", new { revision = draft.GetProperty("revision").GetGuid(), hourlyRate = 40, currency = "USD" });
    }

    private async Task<JsonElement> Get(string who, string path) => await api.As(who).GetFromJsonAsync<JsonElement>(path);
    private Task<HttpResponseMessage> Decide(string path, Guid quoteId, bool approve = true, string who = "alex", string? comment = null) =>
        api.As(who).PostAsJsonAsync($"{path}/decision", new { quoteId, approve, comment });
    private static async Task<(string? Outcome, int? Number, string? Due)> Read(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var d = await response.Content.ReadFromJsonAsync<JsonElement>();
        return (d.GetProperty("outcome").GetString(), d.GetProperty("number").ValueKind == JsonValueKind.Null ? null : d.GetProperty("number").GetInt32(), d.GetProperty("dueDateAfter").GetString());
    }
    private async Task DeliverAll() { var outbox = api.Services.GetRequiredService<OutboxProcessor>(); while (await outbox.RunAsync(default) > 0) { } }

    [Fact]
    public async Task Alex_approves_and_the_numbers_of_the_plan_follow()
    {
        var projectId = await NewProject();
        var (path, quote) = await Quoted(projectId);
        Assert.Equal(("approved", 1, "2027-03-01"), await Read(await Decide(path, quote)));
        var request = await Get("sam", path);
        Assert.Equal(("approved", 1), (request.GetProperty("status").GetString(), request.GetProperty("number").GetInt32()));
        var project = await Get("dana", Org(Seed.Northpine, $"/projects/{projectId}"));
        Assert.Equal(("2027-03-01", 240m), (project.GetProperty("dueDate").GetString(), project.GetProperty("approvedExtras").GetDecimal()));
        Assert.Equal(JsonValueKind.Null, (await Get("sam", Org(Seed.Northpine, $"/projects/{projectId}"))).GetProperty("approvedExtras").ValueKind);

        // The second approval counts on, and an approved request takes no new quote.
        var (second, secondQuote) = await Quoted(projectId, "Second");
        Assert.Equal(("approved", 2, "2027-03-02"), await Read(await Decide(second, secondQuote)));
        Assert.Equal(HttpStatusCode.Conflict, (await api.As("chris").PutAsJsonAsync($"{path}/quote-draft", new { hours = 1, addedWorkingDays = 0, included = "More" })).StatusCode);

        await using var db = api.OwnerDb();
        Assert.Equal("CR-01; version 1; USD 240.00; due 2027-02-26 to 2027-03-01", await db.AuditEvents.Where(a => a.Action == "quote.approved" && a.ProjectId == projectId).OrderBy(a => a.Id).Select(a => a.Detail).FirstAsync());
    }

    [Fact]
    public async Task Many_clicks_give_one_approval_one_number_and_one_date_change()
    {
        var projectId = await NewProject();
        var (path, quote) = await Quoted(projectId);
        var (other, otherQuote) = await Quoted(projectId, "Another");
        var answers = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Decide(path, quote)).Append(Decide(other, otherQuote)));
        var results = new List<(string?, int?, string?)>();
        foreach (var answer in answers) results.Add(await Read(answer));
        Assert.Single(results.Take(6).Distinct());
        Assert.Equal([1, 2], results.Select(r => r.Item2!.Value).Distinct().Order());
        Assert.Equal("2027-03-02", (await Get("dana", Org(Seed.Northpine, $"/projects/{projectId}"))).GetProperty("dueDate").GetString());
        // The opposite answer never replaces the first.
        Assert.Equal(HttpStatusCode.Conflict, (await Decide(path, quote, approve: false)).StatusCode);

        await using var db = api.OwnerDb();
        Assert.Equal(2, await db.QuoteDecisions.CountAsync(d => d.ProjectId == projectId));
        Assert.Equal(2, await db.AuditEvents.CountAsync(a => a.Action == "quote.approved" && a.ProjectId == projectId));
    }

    [Fact]
    public async Task An_old_version_cannot_be_approved_even_at_the_same_moment()
    {
        var (path, first) = await Quoted(await NewProject());
        var second = await Quote(path, hours: 8);
        Assert.Equal(HttpStatusCode.Conflict, (await Decide(path, first)).StatusCode);

        // A third version and an approval of the second at once: one wins and the other is refused.
        (await api.As("chris").PutAsJsonAsync($"{path}/quote-draft", new { hours = 9, addedWorkingDays = 1, included = "x" })).EnsureSuccessStatusCode();
        var (send, decide) = (Send(path), Decide(path, second));
        await Task.WhenAll(send, decide);
        Assert.Single(new[] { (await send).StatusCode, (await decide).StatusCode }, HttpStatusCode.Conflict);
    }

    [Theory, InlineData("dana", HttpStatusCode.Forbidden), InlineData("chris", HttpStatusCode.Forbidden), InlineData("sam", HttpStatusCode.Forbidden), InlineData("robin", HttpStatusCode.Forbidden), InlineData("jo", HttpStatusCode.NotFound), InlineData("nina", HttpStatusCode.NotFound)]
    public async Task Nobody_else_can_decide(string who, HttpStatusCode expected)
    {
        var (path, quote) = await Quoted(await NewProject());
        Assert.Equal(expected, (await Decide(path, quote, who: who)).StatusCode);
        Assert.Equal(expected, (await Decide(path, quote, approve: false, who: who)).StatusCode);
        Assert.Equal("awaitingDecision", (await Get("alex", path)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task A_member_reads_the_quote_but_cannot_decide()
    {
        var projectId = await NewProject();
        var (path, quote) = await Quoted(projectId);
        await using var db = api.OwnerDb();
        var membership = await db.Memberships.SingleAsync(m => m.Id == Seed.MembershipId("alex", Seed.Northpine));
        membership.Role = Domain.Organizations.Role.CustomerMember;
        await db.SaveChangesAsync();
        try
        {
            Assert.Equal(240m, (await Get("alex", $"{path}/quotes"))[0].GetProperty("total").GetDecimal());
            Assert.Equal(HttpStatusCode.Forbidden, (await Decide(path, quote)).StatusCode);
        }
        finally
        {
            membership.Role = Domain.Organizations.Role.CustomerApprover;
            await db.SaveChangesAsync();
        }
    }

    /// <summary>As if the API had forgotten every check: a manager writes an approval straight into PostgreSQL.</summary>
    [Fact]
    public async Task The_database_refuses_an_approval_by_the_team()
    {
        var projectId = await NewProject();
        var (path, quote) = await Quoted(projectId);
        await using var db = api.OwnerDb();
        var ids = await db.Users.Where(u => u.DisplayName == "Chris Hale" || u.DisplayName == "Alex Morgan").ToDictionaryAsync(u => u.DisplayName, u => u.Id);
        foreach (var decidedBy in ids.Values)
        {
            await using var connection = new NpgsqlConnection(api.AppConnection);
            await connection.OpenAsync();
            await using (var set = new NpgsqlCommand($"SELECT set_config('app.user_id', '{ids["Chris Hale"]}', false), set_config('app.org_id', '{Seed.Northpine}', false)", connection)) await set.ExecuteNonQueryAsync();
            await using var insert = new NpgsqlCommand($"""
                INSERT INTO quote_decisions (id, organization_id, project_id, request_id, quote_id, outcome, number, comment, decided_by_user_id, decided_at)
                VALUES (gen_random_uuid(), '{Seed.Northpine}', '{projectId}', '{path.Split('/')[^1]}', '{quote}', 'Approved', 1, '', '{decidedBy}', now())
                """, connection);
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, (await Assert.ThrowsAsync<PostgresException>(() => insert.ExecuteNonQueryAsync())).SqlState);
        }
    }

    [Fact]
    public async Task A_decline_uses_no_number_and_a_new_version_can_follow()
    {
        var projectId = await NewProject();
        var (path, quote) = await Quoted(projectId);
        Assert.Equal(("declined", null, "2027-02-26"), await Read(await Decide(path, quote, approve: false, comment: "Can it cost less?")));
        Assert.Equal("Can it cost less?", (await Get("chris", $"{path}/quotes"))[0].GetProperty("decision").GetProperty("comment").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await api.As("alex").GetAsync($"{path}/receipt")).StatusCode);
        Assert.Equal(("approved", 1, "2027-03-01"), await Read(await Decide(path, await Quote(path, hours: 4))));
        Assert.Equal(160m, (await Get("dana", Org(Seed.Northpine, $"/projects/{projectId}"))).GetProperty("approvedExtras").GetDecimal());
    }

    [Fact]
    public async Task Without_a_due_date_the_approval_still_works()
    {
        var (path, quote) = await Quoted(await NewProject(due: null));
        Assert.Equal(("approved", 1, null), await Read(await Decide(path, quote)));
        Assert.Equal(HttpStatusCode.OK, (await api.As("alex").GetAsync($"{path}/receipt")).StatusCode);
    }

    [Fact]
    public async Task The_receipt_is_a_pdf_for_people_who_may_see_the_price()
    {
        var (path, quote) = await Quoted(await NewProject());
        Assert.Equal(HttpStatusCode.NotFound, (await api.As("alex").GetAsync($"{path}/receipt")).StatusCode);
        await Read(await Decide(path, quote, comment: "Please start soon.\nThank you!"));
        foreach (var (who, expected) in new[] { ("alex", 200), ("dana", 200), ("chris", 200), ("robin", 200), ("sam", 403), ("jo", 404), ("nina", 404) })
            Assert.Equal(expected, (int)(await api.As(who).GetAsync($"{path}/receipt")).StatusCode);

        var response = await api.As("alex").GetAsync($"{path}/receipt");
        Assert.Equal(("application/pdf", "CR-01 receipt.pdf"), (response.Content.Headers.ContentType?.MediaType, response.Content.Headers.ContentDisposition?.FileNameStar));
        var pdf = await response.Content.ReadAsByteArrayAsync();
        Assert.Equal("%PDF"u8.ToArray(), pdf[..4]);
        if (Environment.GetEnvironmentVariable("NODBILL_SAVE_RECEIPT") is { Length: > 0 } file) await File.WriteAllBytesAsync(file, pdf);
    }

    [Fact]
    public async Task The_currency_is_fixed_after_the_first_quote()
    {
        var projectId = await NewProject();
        await Quoted(projectId);
        Assert.Equal(HttpStatusCode.Conflict, (await api.As("dana").PutAsJsonAsync(Org(Seed.Northpine, $"/projects/{projectId}"), new { customerId = Seed.HarborBooks, name = "Euro", currency = "EUR", hourlyRate = 40 })).StatusCode);
    }

    [Fact]
    public async Task Each_step_tells_the_right_people()
    {
        var title = $"Mail {Guid.NewGuid():N}";
        var (path, quote) = await Quoted(await NewProject(), title);
        await Read(await Decide(path, quote, comment: "Go ahead"));
        await DeliverAll();
        var sent = Inbox.Notifications.Where(n => n.Subject.Contains(title)).Reverse().ToList();
        string Email(string key) => Person(key).Email;
        Assert.Equal([(Email("chris"), $"Harbor Books asked for extra work: {title}"), (Email("alex"), $"Northpine Agency sent you a price: {title}"),
            (Email("chris"), $"Alex Morgan approved CR-01: {title}"), (Email("alex"), $"Your approval of CR-01: {title}")], sent.Select(n => (n.To, n.Subject)));
        Assert.Contains("USD 240.00", sent[1].Body);
        Assert.Contains("1 March 2027", sent[2].Body);
        Assert.Contains("Go ahead", sent[2].Body);
        Assert.All(sent, n => Assert.Equal($"/{Seed.Northpine}/requests/{path.Split('/')[^1]}", n.Path));
        Assert.Equal(0, await api.Services.GetRequiredService<OutboxProcessor>().RunAsync(default));
    }

    [Fact]
    public async Task A_failed_email_is_tried_again_and_a_removed_person_gets_nothing()
    {
        await DeliverAll();
        var title = $"Retry {Guid.NewGuid():N}";
        var projectId = await NewProject();
        Inbox.IsDown = true;
        try
        {
            var (path, quote) = await Quoted(projectId, title);
            Assert.Equal("approved", (await Read(await Decide(path, quote))).Outcome);
            await DeliverAll();
            Assert.DoesNotContain(Inbox.Notifications, n => n.Subject.Contains(title));
            Inbox.IsDown = false;
            await DeliverAll(); // Too early.
            Assert.DoesNotContain(Inbox.Notifications, n => n.Subject.Contains(title));

            // Chris leaves the project before the next try.
            (await api.As("dana").DeleteAsync(Org(Seed.Northpine, $"/projects/{projectId}/people/{Seed.MembershipId("chris", Seed.Northpine)}"))).EnsureSuccessStatusCode();
            api.Clock.Ahead = TimeSpan.FromMinutes(2);
            await DeliverAll();
            var sent = Inbox.Notifications.Where(n => n.Subject.Contains(title)).ToList();
            Assert.Equal(2, sent.Count);
            Assert.All(sent, n => Assert.Equal(Person("alex").Email, n.To));
        }
        finally { (Inbox.IsDown, api.Clock.Ahead) = (false, TimeSpan.Zero); }
    }

    [Fact]
    public async Task An_email_with_a_price_never_reaches_someone_who_became_a_team_member()
    {
        var title = $"Level {Guid.NewGuid():N}";
        var (path, quote) = await Quoted(await NewProject(), title);
        await DeliverAll();
        await Read(await Decide(path, quote));
        await using var db = api.OwnerDb();
        var chris = await db.Memberships.SingleAsync(m => m.Id == Seed.MembershipId("chris", Seed.Northpine));
        chris.Role = Domain.Organizations.Role.TeamMember;
        await db.SaveChangesAsync();
        try
        {
            await DeliverAll();
            Assert.DoesNotContain(Inbox.Notifications, n => n.Subject.Contains(title) && n.Subject.Contains("approved"));
            Assert.Contains(Inbox.Notifications, n => n.Subject.Contains(title) && n.Subject.StartsWith("Your approval", StringComparison.Ordinal));
        }
        finally
        {
            chris.Role = Domain.Organizations.Role.Manager;
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task After_the_last_try_it_stops()
    {
        await DeliverAll();
        var title = $"Stop {Guid.NewGuid():N}";
        await Id(await api.As("alex").PostAsJsonAsync(Requests, new { projectId = Seed.StoreRefresh, title }));
        Inbox.IsDown = true;
        try
        {
            foreach (var wait in OutboxMessage.Waits.Prepend(TimeSpan.Zero))
            {
                api.Clock.Ahead += wait + TimeSpan.FromSeconds(1);
                await DeliverAll();
            }
            await using var db = api.OwnerDb();
            var message = await db.OutboxMessages.SingleAsync(m => m.Subject.Contains(title));
            Assert.Equal((6, true, false), (message.Attempts, message.GivenUpAt is not null, message.SentAt is not null));
        }
        finally { (Inbox.IsDown, api.Clock.Ahead) = (false, TimeSpan.Zero); }
    }
}
