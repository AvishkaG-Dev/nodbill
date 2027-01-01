using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Nodbill.TestHost;
using Npgsql;
using static Nodbill.IntegrationTests.ApiFixture;

namespace Nodbill.IntegrationTests.Api;

/// <summary>NB-006.</summary>
public class TimeTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static readonly string[] Everyone = ["chris", "sam", "jo", "robin", "alex"];
    private static readonly string Day = DateTime.UtcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
    private static string P(Guid projectId, string path = "") => Org(Seed.Northpine, $"/projects/{projectId}{path}");
    private static string Tasks(string path = "") => Org(Seed.Northpine, $"/tasks{path}");
    private static string Entries(string path = "") => Org(Seed.Northpine, $"/time/entries{path}");

    private static async Task<Guid> Id(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }
    private async Task<JsonElement> Get(string who, string path) => await api.As(who).GetFromJsonAsync<JsonElement>(path);
    private static decimal? Number(JsonElement e, string name) => e.GetProperty(name).ValueKind == JsonValueKind.Null ? null : e.GetProperty(name).GetDecimal();

    private object Project(string name, bool shareHours, decimal? plannedHours = 80) =>
        new { customerId = Seed.HarborBooks, name, currency = "USD", hourlyRate = 40, agreedPrice = 3200, plannedHours, shareHours };
    private async Task<(Guid Id, string Name)> NewProject(bool shareHours = false, decimal? plannedHours = 80)
    {
        var name = $"P {Guid.NewGuid():N}";
        var id = await Id(await api.As("dana").PostAsJsonAsync(Org(Seed.Northpine, "/projects"), Project(name, shareHours, plannedHours)));
        (await api.As("dana").PostAsJsonAsync(P(id, "/people"), new { membershipIds = Everyone.Select(p => Seed.MembershipId(p, Seed.Northpine)) })).EnsureSuccessStatusCode();
        return (id, name);
    }
    private async Task<Guid> NewTask(Guid projectId, string title = "Checkout redesign", string? person = "sam", bool shared = false, decimal? plannedHours = 40) =>
        await Id(await api.As("chris").PostAsJsonAsync(P(projectId, "/tasks"), new { title, assigneeId = person is null ? (Guid?)null : Seed.MembershipId(person, Seed.Northpine), plannedHours, shared }));
    private Task<HttpResponseMessage> Log(Guid? taskId, decimal hours, string who = "sam", Guid? requestId = null, string? date = null) =>
        api.As(who).PostAsJsonAsync(Entries(), new { taskId, requestId, hours, date = date ?? Day, note = "" });
    private async Task Fill(Guid taskId, decimal hours, string who = "sam")
    {
        for (; hours > 0; hours -= 24) await Id(await Log(taskId, Math.Min(hours, 24), who));
    }
    private async Task<Guid> ExtraWork(Guid projectId, bool started = true)
    {
        var requests = Org(Seed.Northpine, "/requests");
        var id = await Id(await api.As("alex").PostAsJsonAsync(requests, new { projectId, title = "Export orders" }));
        (await api.As("chris").PutAsJsonAsync($"{requests}/{id}/quote-draft", new { hours = 6, addedWorkingDays = 0, included = "Work" })).EnsureSuccessStatusCode();
        var revision = (await Get("chris", $"{requests}/{id}/quote-draft")).GetProperty("revision").GetGuid();
        var quoteId = await Id(await api.As("chris").PostAsJsonAsync($"{requests}/{id}/quotes", new { revision, hourlyRate = 40, currency = "USD" }));
        (await api.As("alex").PostAsJsonAsync($"{requests}/{id}/decision", new { quoteId, approve = true })).EnsureSuccessStatusCode();
        if (started) (await api.As("sam").PostAsync($"{requests}/{id}/start", null)).EnsureSuccessStatusCode();
        return id;
    }

    [Fact]
    public async Task Agreed_hours_and_extra_work_are_counted_apart()
    {
        var (project, _) = await NewProject();
        var task = await NewTask(project);
        await Fill(task, 52);
        var extra = await ExtraWork(project);
        await Id(await Log(null, 6, requestId: extra));

        var time = await Get("chris", P(project, "/time"));
        Assert.Equal((80, 52, 28, 0, "ok"), (Number(time, "plannedHours"), Number(time, "usedHours"), Number(time, "hoursLeft"), Number(time, "hoursOver"), time.GetProperty("level").GetString()));
        var line = Assert.Single(time.GetProperty("extraWork").EnumerateArray());
        Assert.Equal((1, 6, 6), (line.GetProperty("number").GetInt32(), Number(line, "plannedHours"), Number(line, "usedHours")));

        // An overrun only warns. The price and the amounts stay as they were.
        var before = await (await api.As("chris").GetAsync(Org(Seed.Northpine, $"/billing/totals?projectId={project}"))).Content.ReadAsStringAsync();
        foreach (var (hours, level, left, over) in new[] { (8m, "low", 20m, 0m), (20m, "full", 0m, 0m), (1.5m, "over", 0m, 1.5m) })
        {
            await Id(await Log(task, hours));
            time = await Get("chris", P(project, "/time"));
            Assert.Equal((level, left, over), (time.GetProperty("level").GetString(), Number(time, "hoursLeft"), Number(time, "hoursOver")));
        }
        Assert.Equal(before, await (await api.As("chris").GetAsync(Org(Seed.Northpine, $"/billing/totals?projectId={project}"))).Content.ReadAsStringAsync());
        Assert.Equal(3200, Number(await Get("chris", P(project)), "agreedPrice"));
        var fullest = (await Get("dana", Org(Seed.Northpine, "/time/projects"))).EnumerateArray().Single(p => p.GetProperty("projectId").GetGuid() == project);
        Assert.Equal("over", fullest.GetProperty("level").GetString());
    }

    [Fact]
    public async Task Hours_by_person_stay_private()
    {
        var (project, _) = await NewProject();
        var task = await NewTask(project);
        await Fill(task, 5);
        var secret = await Id(await Log(task, 3, "jo"));

        Assert.Equal(5, Number((await Get("sam", Tasks($"?projectId={project}")))[0], "usedHours"));
        Assert.Equal(8, Number((await Get("chris", Tasks($"?projectId={project}")))[0], "usedHours"));
        Assert.Equal(JsonValueKind.Null, (await Get("robin", Tasks($"?projectId={project}")))[0].GetProperty("usedHours").ValueKind);
        Assert.Equal(["Sam Lee"], (await Get("sam", Entries($"?projectId={project}"))).EnumerateArray().Select(e => e.GetProperty("person").GetString()));
        Assert.Equal(2, (await Get("chris", Entries($"?projectId={project}"))).GetArrayLength());
        Assert.Empty((await Get("chris", Entries($"?projectId={project}&mine=true"))).EnumerateArray());
        foreach (var who in new[] { "sam", "robin", "alex" })
            Assert.Equal(JsonValueKind.Null, (await Get(who, P(project, "/time"))).GetProperty("usedHours").ValueKind);
        foreach (var who in new[] { "robin", "alex" }) Assert.Equal(HttpStatusCode.Forbidden, (await api.As(who).GetAsync(Entries())).StatusCode);
        foreach (var who in new[] { "sam", "robin", "alex" }) Assert.Equal(HttpStatusCode.Forbidden, (await api.As(who).GetAsync(Org(Seed.Northpine, "/time/projects"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.As("nina").GetAsync(P(project, "/time"))).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await api.As("sam").DeleteAsync(Entries($"/{secret}"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await api.As("chris").DeleteAsync(Entries($"/{secret}"))).StatusCode);
        Assert.Equal(5, Number(await Get("chris", P(project, "/time")), "usedHours"));
        await using var db = api.OwnerDb();
        Assert.Equal((1, 1), (await db.TimeEntries.CountAsync(e => e.Id == secret && e.RemovedAt != null), await db.AuditEvents.CountAsync(a => a.Action == "time.removed" && a.SubjectId == secret)));
    }

    /// <summary>As if the API had forgotten every check.</summary>
    [Fact]
    public async Task The_database_keeps_hours_private_too()
    {
        var (project, _) = await NewProject(shareHours: false);
        var task = await NewTask(project);
        await Fill(task, 5);
        await Fill(task, 3, "jo");
        string count = $"SELECT count(*)::text FROM time_entries WHERE project_id = '{project}'", total = $"SELECT coalesce(shared_hours('{project}')::text, 'hidden')";
        foreach (var (who, sql, expected) in new[] { ("Sam Lee", count, "1"), ("Chris Hale", count, "2"), ("Robin Shah", count, "0"), ("Alex Morgan", count, "0"), ("Alex Morgan", total, "hidden"),
            ("Alex Morgan", $"SELECT count(*)::text FROM tasks WHERE project_id = '{project}'", "0") })
            Assert.Equal(expected, await AsApp(who, sql));
        foreach (var (who, person) in new[] { ("Sam Lee", "Jo Park"), ("Robin Shah", "Robin Shah"), ("Alex Morgan", "Alex Morgan") })
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, (await Assert.ThrowsAsync<PostgresException>(() => AsApp(who, $"""
                INSERT INTO time_entries (id, organization_id, project_id, task_id, user_id, hours, date, note, added_at)
                VALUES (gen_random_uuid(), '{Seed.Northpine}', '{project}', '{task}', (SELECT id FROM users WHERE display_name = '{person}'), 1, '2027-02-12', '', now()) RETURNING 'added'
                """))).SqlState);
    }

    private async Task<string> AsApp(string name, string sql)
    {
        await using var db = api.OwnerDb();
        var userId = await db.Users.Where(u => u.DisplayName == name).Select(u => u.Id).SingleAsync();
        await using var connection = new NpgsqlConnection(api.AppConnection);
        await connection.OpenAsync();
        await using (var set = new NpgsqlCommand($"SELECT set_config('app.user_id', '{userId}', false), set_config('app.org_id', '{Seed.Northpine}', false)", connection)) await set.ExecuteNonQueryAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (string)(await command.ExecuteScalarAsync())!;
    }

    [Fact]
    public async Task A_customer_sees_only_what_is_shared()
    {
        var (project, name) = await NewProject(shareHours: false);
        await NewTask(project, "Team plan");
        await Fill(await NewTask(project, "New product page", shared: true), 20);

        var task = Assert.Single((await Get("alex", Tasks($"?projectId={project}"))).EnumerateArray());
        Assert.Equal("New product page", task.GetProperty("title").GetString());
        foreach (var hidden in new[] { "assignee", "assigneeId", "plannedHours", "usedHours" }) Assert.Equal(JsonValueKind.Null, task.GetProperty(hidden).ValueKind);
        var time = await Get("alex", P(project, "/time"));
        foreach (var hidden in new[] { "plannedHours", "usedHours", "hoursLeft", "level" }) Assert.Equal(JsonValueKind.Null, time.GetProperty(hidden).ValueKind);

        (await api.As("dana").PutAsJsonAsync(P(project), Project(name, shareHours: true))).EnsureSuccessStatusCode();
        time = await Get("alex", P(project, "/time"));
        Assert.Equal((80, 20, 60), (Number(time, "plannedHours"), Number(time, "usedHours"), Number(time, "hoursLeft")));
        Assert.Empty(time.GetProperty("extraWork").EnumerateArray());
        (await api.As("dana").PutAsJsonAsync(P(project), Project(name, shareHours: false))).EnsureSuccessStatusCode();
        Assert.Equal(JsonValueKind.Null, (await Get("alex", P(project, "/time"))).GetProperty("usedHours").ValueKind);
    }

    [Fact]
    public async Task An_entry_needs_one_thing_to_work_on_and_sensible_hours()
    {
        var (project, _) = await NewProject();
        var task = await NewTask(project);
        var (started, waiting) = (await ExtraWork(project), await ExtraWork(project, started: false));
        foreach (var hours in new[] { 0, -1, 24.01m, 1.005m }) Assert.Equal(HttpStatusCode.BadRequest, (await Log(task, hours)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Log(null, 1)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Log(task, 1, requestId: started)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Log(task, 1, date: "2072-01-01")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Log(null, 1, requestId: waiting)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Log(Guid.NewGuid(), 1)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Log(task, 0.25m)).StatusCode);
        foreach (var who in new[] { "robin", "alex" }) Assert.Equal(HttpStatusCode.Forbidden, (await Log(task, 1, who)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Log(task, 1, "nina")).StatusCode);
    }

    [Fact]
    public async Task Managers_plan_tasks_and_the_team_moves_them()
    {
        var (project, _) = await NewProject();
        var task = await NewTask(project);
        object change = new { title = "New name", shared = true };
        foreach (var (who, plan, move) in new[] { ("sam", 403, 204), ("robin", 403, 403), ("nina", 404, 404), ("dana", 204, 204) })
        {
            Assert.Equal(plan, (int)(await api.As(who).PutAsJsonAsync(Tasks($"/{task}"), change)).StatusCode);
            Assert.Equal(move, (int)(await api.As(who).PutAsJsonAsync(Tasks($"/{task}/status"), new { status = "inProgress" })).StatusCode);
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await api.As("alex").PutAsJsonAsync(Tasks($"/{task}/status"), new { status = "done" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.As("sam").PostAsJsonAsync(P(project, "/tasks"), change)).StatusCode);
        foreach (var wrong in new object[] { new { title = " " }, new { title = "x", plannedHours = 0 }, new { title = "x", assigneeId = Seed.MembershipId("robin", Seed.Northpine) }, new { title = "x", assigneeId = Seed.MembershipId("nina", Seed.Redwood) } })
            Assert.Equal(HttpStatusCode.BadRequest, (await api.As("chris").PostAsJsonAsync(P(project, "/tasks"), wrong)).StatusCode);

        await Fill(task, 1);
        Assert.Equal(HttpStatusCode.Conflict, (await api.As("chris").DeleteAsync(Tasks($"/{task}"))).StatusCode);
        var empty = await NewTask(project);
        Assert.Equal(HttpStatusCode.Forbidden, (await api.As("sam").DeleteAsync(Tasks($"/{empty}"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await api.As("chris").DeleteAsync(Tasks($"/{empty}"))).StatusCode);

        await using var db = api.OwnerDb();
        Assert.Equal(["ToDo to InProgress"], await db.AuditEvents.Where(a => a.Action == "task.moved" && a.SubjectId == task).Select(a => a.Detail!).ToListAsync());
    }

    [Fact]
    public async Task Leaving_a_project_frees_open_tasks_and_keeps_the_hours()
    {
        var (project, _) = await NewProject();
        var (open, done) = (await NewTask(project, "Open", "jo"), await NewTask(project, "Finished", "jo"));
        await Fill(open, 4, "jo");
        (await api.As("jo").PutAsJsonAsync(Tasks($"/{done}/status"), new { status = "done" })).EnsureSuccessStatusCode();
        (await api.As("chris").DeleteAsync(P(project, $"/people/{Seed.MembershipId("jo", Seed.Northpine)}"))).EnsureSuccessStatusCode();
        var tasks = (await Get("chris", Tasks($"?projectId={project}"))).EnumerateArray().ToDictionary(t => t.GetProperty("title").GetString()!, t => t.GetProperty("assignee").GetString());
        Assert.Equal((null, "Jo Park"), (tasks["Open"], tasks["Finished"]));
        Assert.Equal(4, Number(await Get("chris", P(project, "/time")), "usedHours"));
        // The finished task can still get a new name, but the open one cannot go back to Jo.
        var jo = Seed.MembershipId("jo", Seed.Northpine);
        Assert.Equal(HttpStatusCode.NoContent, (await api.As("chris").PutAsJsonAsync(Tasks($"/{done}"), new { title = "Finished early", assigneeId = jo, shared = false })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await api.As("chris").PutAsJsonAsync(Tasks($"/{open}"), new { title = "Open", assigneeId = jo, shared = false })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Log(open, 1, "jo")).StatusCode);
    }

    [Fact]
    public async Task A_new_level_without_work_frees_the_tasks()
    {
        var (project, _) = await NewProject();
        await NewTask(project, person: "jo");
        var person = Org(Seed.Northpine, $"/people/{Seed.MembershipId("jo", Seed.Northpine)}");
        (await api.As("dana").PatchAsJsonAsync(person, new { role = "finance" })).EnsureSuccessStatusCode();
        try { Assert.Equal(JsonValueKind.Null, (await Get("chris", Tasks($"?projectId={project}")))[0].GetProperty("assignee").ValueKind); }
        finally { (await api.As("dana").PatchAsJsonAsync(person, new { role = "teamMember" })).EnsureSuccessStatusCode(); }
    }
}
