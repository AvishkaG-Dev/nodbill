using Nodbill.TestHost;
using Npgsql;

namespace Nodbill.IntegrationTests.Persistence;

/// <summary>Talks to PostgreSQL directly with the API's own role, as if the API had forgotten every check.</summary>
public class DatabaseIsolationTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    [Theory]
    [InlineData("dana", 1, 3)] // Owner: all three.
    [InlineData("jo", 1, 2)]   // Not Booking site.
    [InlineData("nina", 1, 0)] // Another organization's owner.
    [InlineData("nina", 2, 1)]
    [InlineData("alex", 2, 1)]
    [InlineData(null, 1, 0)]
    public async Task Projects_follow_the_person(string? person, int organization, int expected)
    {
        var userId = person is null ? "" : await OwnerScalar($"SELECT id::text FROM users WHERE email LIKE '{person}@%'");
        Assert.Equal(expected.ToString(), await AppScalar(userId, (organization == 1 ? Seed.Northpine : Seed.Redwood).ToString(), "SELECT count(*)::text FROM projects"));
    }

    [Theory, InlineData("organizations"), InlineData("memberships"), InlineData("customers"), InlineData("projects"), InlineData("project_access"), InlineData("change_requests"), InlineData("request_files"), InlineData("quotes"), InlineData("quote_drafts"), InlineData("quote_decisions"), InlineData("invoice_records"), InlineData("tasks"), InlineData("time_entries"), InlineData("outbox_messages"), InlineData("invitations"), InlineData("invitation_projects"), InlineData("audit_events")]
    public async Task With_nobody_signed_in_there_are_no_rows(string table) => Assert.Equal("0", await AppScalar("", "", $"SELECT count(*)::text FROM {table}"));

    [Fact]
    public async Task Another_organization_cannot_be_written_to()
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => AppScalar("", Seed.Redwood.ToString(),
            $"INSERT INTO customers (id, organization_id, name) VALUES (gen_random_uuid(), '{Seed.Northpine}', 'x') RETURNING name"));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    [Theory, InlineData("UPDATE audit_events SET action = 'x'"), InlineData("DELETE FROM audit_events"), InlineData("DELETE FROM memberships"), InlineData("UPDATE quotes SET total = 1"), InlineData("DELETE FROM quotes"), InlineData("UPDATE quote_decisions SET number = 9"), InlineData("DELETE FROM quote_decisions"), InlineData("UPDATE invoice_records SET number = 'x'"), InlineData("DELETE FROM invoice_records"), InlineData("UPDATE time_entries SET hours = 1"), InlineData("DELETE FROM time_entries"), InlineData("UPDATE change_requests SET title = 'x'"), InlineData("ALTER TABLE projects DISABLE ROW LEVEL SECURITY")]
    public async Task History_and_rules_cannot_be_changed(string sql) =>
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, (await Assert.ThrowsAsync<PostgresException>(() => AppScalar("", Seed.Northpine.ToString(), sql))).SqlState);

    [Fact]
    public async Task Outside_an_organization_only_invitations_to_my_email_are_visible()
    {
        foreach (var name in new[] { "mine", "theirs" }) await api.InviteAsync(api.As("dana"), Seed.Northpine, $"{name}@example.com", "teamMember");
        const string all = "SELECT coalesce(string_agg(email, ','), '') FROM invitations";
        Assert.Equal("mine@example.com", await AppScalar("", "", $"SELECT set_config('app.email', 'mine@example.com', false); {all}", last: true));
        Assert.Equal("", await AppScalar("", Seed.Redwood.ToString(), $"SELECT set_config('app.email', 'mine@example.com', false); {all}", last: true));
    }

    /// <summary>Fails when someone adds an organization table and forgets its policy.</summary>
    [Fact]
    public async Task Every_organization_table_has_row_level_security() => Assert.Equal("", await OwnerScalar("""
        SELECT coalesce(string_agg(c.relname, ', '), '') FROM pg_class c JOIN pg_attribute a ON a.attrelid = c.oid
        WHERE c.relkind = 'r' AND a.attname = 'organization_id' AND NOT c.relrowsecurity
        """));

    private async Task<string> AppScalar(string userId, string orgId, string sql, bool last = false)
    {
        await using var connection = new NpgsqlConnection(api.AppConnection);
        await connection.OpenAsync();
        await using (var set = new NpgsqlCommand("SELECT set_config('app.user_id', $1, false), set_config('app.org_id', $2, false)", connection) { Parameters = { new() { Value = userId }, new() { Value = orgId } } })
            await set.ExecuteNonQueryAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        if (!last) return (string?)await command.ExecuteScalarAsync() ?? "";
        // Two statements: skip the setting and read the answer.
        await using var reader = await command.ExecuteReaderAsync();
        await reader.NextResultAsync();
        return await reader.ReadAsync() ? reader.GetString(0) : "";
    }

    private async Task<string> OwnerScalar(string sql)
    {
        await using var connection = new NpgsqlConnection(api.OwnerConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (string?)await command.ExecuteScalarAsync() ?? "";
    }
}
