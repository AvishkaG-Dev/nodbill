using Nodbill.TestHost;
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Nodbill.Contracts.Common;
using Nodbill.Contracts.Organizations;
using Nodbill.Contracts.Users;
using Npgsql;

namespace Nodbill.IntegrationTests.Api;

public class CreateOrganizationTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static TestPerson NewPerson(string name = "Lee Ward") => new("new", name, $"{Guid.NewGuid():N}@example.com", Guid.NewGuid(), "");
    private static Task<HttpResponseMessage> Create(HttpClient client, string? name) => client.PostAsJsonAsync("/api/v1/orgs", new { name });
    private static async Task<Guid> Id(HttpResponseMessage response) => (await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<CreateOrganizationResponse>())!.OrganizationId;
    private static async Task<MeResponse> Me(HttpClient client) => (await client.GetFromJsonAsync<MeResponse>("/api/v1/me", Json))!;
    private static readonly System.Text.Json.JsonSerializerOptions Json = new(System.Text.Json.JsonSerializerDefaults.Web)
    { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter(System.Text.Json.JsonNamingPolicy.CamelCase) } };

    [Fact]
    public async Task A_new_person_becomes_the_owner_and_sees_only_their_organization()
    {
        var person = api.As(NewPerson());
        Assert.Empty((await Me(person)).Organizations);
        var id = await Id(await Create(person, "  Lee Studio "));

        var mine = Assert.Single((await Me(person)).Organizations);
        Assert.Equal((id, "Lee Studio", UserRole.Owner), (mine.Id, mine.Name, mine.Role));
        Assert.Equal(HttpStatusCode.OK, (await person.GetAsync(ApiFixture.Org(id, "/people"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await person.GetAsync(ApiFixture.Org(Seed.Northpine))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await api.As("dana").GetAsync(ApiFixture.Org(id))).StatusCode);
        await using var db = api.OwnerDb();
        Assert.Equal("organization.created", (await db.AuditEvents.SingleAsync(a => a.OrganizationId == id)).Action);
    }

    [Theory, InlineData(null), InlineData("   "), InlineData("long")]
    public async Task A_bad_name_saves_nothing(string? name)
    {
        var person = api.As(NewPerson());
        Assert.Equal(HttpStatusCode.BadRequest, (await Create(person, name == "long" ? new string('x', 201) : name)).StatusCode);
        Assert.Empty((await Me(person)).Organizations);
    }

    [Fact]
    public async Task Repeating_makes_one_organization_and_a_second_is_refused()
    {
        var person = api.As(NewPerson());
        await Me(person);
        var ids = await Task.WhenAll((await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Create(person, "Lee Studio")))).Select(Id));
        Assert.Single(ids.Distinct());
        Assert.Equal(HttpStatusCode.Conflict, (await Create(person, "Another")).StatusCode);
        Assert.Single((await Me(person)).Organizations);
    }

    [Fact]
    public async Task Sign_in_is_required() => Assert.Equal(HttpStatusCode.Unauthorized, (await Create(api.CreateClient(), "Lee Studio")).StatusCode);

    [Fact]
    public async Task A_missing_name_falls_back_to_the_email()
    {
        var person = NewPerson("unknown");
        Assert.Equal(person.Email, (await Me(api.As(person))).Name);
    }

    /// <summary>Talks to PostgreSQL with the API's own role, as if the API had forgotten the check.</summary>
    [Fact]
    public async Task The_database_refuses_an_organization_in_another_name()
    {
        await using var owner = api.OwnerDb();
        var ids = await owner.Users.Where(u => u.Email!.StartsWith("dana@") || u.Email.StartsWith("nina@")).Select(u => u.Id).ToListAsync();
        var org = Guid.NewGuid();
        await using var connection = new NpgsqlConnection(api.AppConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"""
            SELECT set_config('app.user_id', '{ids[0]}', false), set_config('app.org_id', '{org}', false);
            INSERT INTO organizations (id, name, created_at, created_by_user_id) VALUES ('{org}', 'x', now(), '{ids[1]}');
            """, connection);
        var error = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync());
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }
}
