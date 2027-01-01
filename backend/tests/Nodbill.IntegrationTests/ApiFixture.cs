using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Nodbill.Infrastructure.Persistence;
using Nodbill.TestHost;
using Npgsql;

namespace Nodbill.IntegrationTests;

public sealed class TestClock : TimeProvider
{
    public TimeSpan Ahead { get; set; }
    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + Ahead;
}

/// <summary>A real PostgreSQL database per test class, with fresh sample data, dropped at the end.</summary>
public sealed class ApiFixture : WebApplicationFactory<TestSignIn>, IAsyncLifetime
{
    private static readonly string DatabaseServer = Environment.GetEnvironmentVariable("NODBILL_TEST_SERVER") ?? "Host=127.0.0.1;Port=5433";
    private static readonly string Password = Environment.GetEnvironmentVariable("NODBILL_TEST_PASSWORD") ?? "nodbill_local_only";
    private readonly string _database = $"nodbill_test_{Guid.NewGuid():N}";

    public string AppConnection => $"{DatabaseServer};Database={_database};Username=nodbill_app;Password={Password}";
    public string OwnerConnection => $"{DatabaseServer};Database={_database};Username=nodbill_owner;Password={Password}";
    public TestClock Clock { get; } = new();
    public TestSignIn SignIn => Services.GetRequiredService<TestSignIn>();

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment("Testing")
        .UseSetting("ConnectionStrings:App", AppConnection).UseSetting("RateLimits:InvitationsPerMinute", "10000").UseSetting("Outbox:Enabled", "false")
        .ConfigureServices(s => s.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock)));

    public async Task InitializeAsync()
    {
        await using var db = OwnerDb();
        await db.Database.MigrateAsync();
        await Seed.RunAsync(db);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await using var db = OwnerDb();
        await db.Database.EnsureDeletedAsync();
    }

    public NodbillDbContext OwnerDb() => new(new DbContextOptionsBuilder<NodbillDbContext>().UseNpgsql(OwnerConnection).Options);

    public static TestPerson Person(string key) => TestSignIn.People.Single(p => p.Key == key);
    public HttpClient As(string key) => WithToken(SignIn.CreateToken(Person(key)));
    public HttpClient As(TestPerson person) => WithToken(SignIn.CreateToken(person));
    public HttpClient WithToken(string token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static string Org(Guid orgId, string path = "") => $"/api/v1/orgs/{orgId}{path}";

    /// <summary>Sends an invitation as the given person and returns the secret from the test inbox.</summary>
    public async Task<string> InviteAsync(HttpClient inviter, Guid orgId, string email, string role, Guid? customerId = null, params Guid[] projectIds)
    {
        var response = await inviter.PostAsJsonAsync(Org(orgId, "/invitations"), new { email, role, customerId, projectIds });
        response.EnsureSuccessStatusCode();
        return Services.GetRequiredService<TestInbox>().Emails.First(e => e.To == email).Link.Split('#')[1];
    }
}
