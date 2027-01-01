using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nodbill.Application.Features.Users;
using Nodbill.TestHost;

namespace Nodbill.IntegrationTests.Api;

public class ErrorHandlingTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private sealed class BrokenUserService : IUserService
    {
        public Task<MeResult> GetMeAsync(CancellationToken ct) => throw new InvalidOperationException("private detail");
    }

    private sealed class LogLines : ILoggerProvider, ILogger
    {
        public List<string> Lines { get; } = [];
        public ILogger CreateLogger(string category) => this;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => level >= LogLevel.Error;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? error, Func<TState, Exception?, string> format)
        {
            if (!IsEnabled(level)) return;
            lock (Lines) Lines.Add($"{format(state, error)} {error?.Message}");
        }
        public void Dispose() { }
    }

    [Fact]
    public async Task An_unexpected_error_is_logged_and_answered_without_its_details()
    {
        var log = new LogLines();
        await using var broken = api.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddScoped<IUserService, BrokenUserService>().AddSingleton<ILoggerProvider>(log)));
        var (status, problem, body) = await GetMe(broken);

        Assert.Equal((HttpStatusCode.InternalServerError, "unexpected"), (status, problem.Type));
        Assert.DoesNotContain("private detail", body);
        var traceId = problem.Extensions["traceId"]!.ToString()!;
        Assert.NotEmpty(traceId);
        Assert.Contains(log.Lines, line => line.Contains(traceId) && line.Contains("private detail") && line.Contains("GET /api/v1/me"));
        Assert.DoesNotContain(log.Lines, line => line.Contains("dana@"));
    }

    [Fact]
    public async Task A_missing_database_is_answered_as_unavailable()
    {
        await using var broken = api.WithWebHostBuilder(b => b.UseSetting("ConnectionStrings:App", "Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x;Timeout=3"));
        var (status, problem, _) = await GetMe(broken);
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "unavailable"), (status, problem.Type));
        Assert.True(problem.Extensions.ContainsKey("traceId"));
    }

    private static async Task<(HttpStatusCode Status, ProblemDetails Problem, string Body)> GetMe(WebApplicationFactory<TestSignIn> app)
    {
        var client = app.CreateClient();
        var token = app.Services.GetRequiredService<TestSignIn>().CreateToken(ApiFixture.Person("dana"));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await client.GetAsync("/api/v1/me");
        return (response.StatusCode, (await response.Content.ReadFromJsonAsync<ProblemDetails>())!, await response.Content.ReadAsStringAsync());
    }
}
