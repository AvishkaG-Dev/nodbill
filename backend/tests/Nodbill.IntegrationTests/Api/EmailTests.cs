using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MimeKit;
using Nodbill.Application.Abstractions.Messaging;
using Nodbill.Infrastructure;
using Nodbill.TestHost;

namespace Nodbill.IntegrationTests.Api;

/// <summary>Uses a small mail server on this computer. Nothing leaves it.</summary>
public class EmailTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static readonly InvitationEmail Invitation = new("lee@example.com", "Smith & <b>Sons</b>", "Dana Cole", Guid.NewGuid(), new string('s', 43), new(2027, 1, 8, 0, 0, 0, TimeSpan.Zero));

    private static IInvitationSender Sender(string? folder, params (string Key, string Value)[] email)
    {
        var services = new ServiceCollection().AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(
            email.Select(e => KeyValuePair.Create($"Email:{e.Key}", (string?)e.Value)).Append(new("App:PublicOrigin", "https://app.example"))).Build());
        services.AddInfrastructure(folder);
        return services.BuildServiceProvider().GetRequiredService<IInvitationSender>();
    }

    [Fact]
    public async Task The_email_has_the_link_and_shows_names_as_plain_text()
    {
        using var server = new MailServer(accept: true);
        Assert.True(await Sender(null, ("Host", "127.0.0.1"), ("Port", server.Port), ("From", "Nodbill <hello@example.com>")).SendAsync(Invitation, default));

        var message = await server.Message;
        Assert.Equal("lee@example.com", message.To.Mailboxes.Single().Address);
        Assert.Equal(("Nodbill", "hello@example.com"), (message.From.Mailboxes.Single().Name, message.From.Mailboxes.Single().Address));
        Assert.Equal("Dana Cole invited you to Smith & <b>Sons</b>", message.Subject);
        Assert.Contains(Invitation.Link("https://app.example"), message.TextBody);
        Assert.Contains($"href=\"{Invitation.Link("https://app.example")}\"", message.HtmlBody);
        Assert.Contains("8 January 2027", message.TextBody);
        Assert.Contains("Smith &amp; &lt;b&gt;Sons&lt;/b&gt;", message.HtmlBody);
        Assert.DoesNotContain("<b>Sons", message.HtmlBody);
    }

    [Fact]
    public async Task A_refused_email_or_missing_server_is_reported()
    {
        using var server = new MailServer(accept: false);
        Assert.False(await Sender(null, ("Host", "127.0.0.1"), ("Port", server.Port), ("From", "hello@example.com")).SendAsync(Invitation, default));
        Assert.False(await Sender(null, ("Host", "127.0.0.1"), ("Port", "1"), ("From", "hello@example.com")).SendAsync(Invitation, default));
    }

    [Fact]
    public void Unfinished_settings_never_look_ready()
    {
        Assert.False(Sender(null).IsReady);
        Assert.False(Sender(null, ("Host", "smtp.example.com"), ("Password", "<app password>"), ("From", "a@example.com")).IsReady);
        Assert.Contains("Email:From", Assert.Throws<InvalidOperationException>(() => Sender(null, ("Host", "smtp.example.com"), ("Password", "x"), ("From", "nobody"))).Message);
    }

    private sealed class BrokenSender : IInvitationSender
    {
        public bool IsReady => true;
        public Task<bool> SendAsync(InvitationEmail email, CancellationToken ct) => Task.FromResult(false);
    }

    [Fact]
    public async Task When_sending_fails_the_person_is_told_and_can_send_again()
    {
        await using var broken = api.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<IInvitationSender, BrokenSender>()));
        var client = broken.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", broken.Services.GetRequiredService<TestSignIn>().CreateToken(ApiFixture.Person("dana")));
        var response = await client.PostAsJsonAsync(ApiFixture.Org(Seed.Northpine, "/invitations"), new { email = "again@example.com", role = "teamMember" });
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("email-failed", (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Type);

        await api.InviteAsync(api.As("dana"), Seed.Northpine, "again@example.com", "teamMember");
        await using var db = api.OwnerDb();
        Assert.Equal(1, await db.Invitations.CountAsync(i => i.Email == "again@example.com" && i.RevokedAt == null));
    }

    /// <summary>Just enough SMTP for one message.</summary>
    private sealed class MailServer : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        public string Port { get; }
        public Task<MimeMessage> Message { get; }

        public MailServer(bool accept)
        {
            _listener.Start();
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port.ToString();
            Message = ReceiveAsync(accept);
        }

        private async Task<MimeMessage> ReceiveAsync(bool accept)
        {
            using var client = await _listener.AcceptTcpClientAsync();
            using var reader = new StreamReader(client.GetStream());
            await using var writer = new StreamWriter(client.GetStream()) { AutoFlush = true, NewLine = "\r\n" };
            var message = new MimeMessage();
            await writer.WriteLineAsync("220 test");
            while (await reader.ReadLineAsync() is { } line)
            {
                if (line.StartsWith("DATA"))
                {
                    await writer.WriteLineAsync("354 go");
                    var body = new StringWriter { NewLine = "\r\n" };
                    while (await reader.ReadLineAsync() is { } part && part != ".") body.WriteLine(part.StartsWith("..") ? part[1..] : part);
                    message = await MimeMessage.LoadAsync(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(body.ToString())));
                }
                await writer.WriteLineAsync(line.StartsWith("RCPT") && !accept ? "550 no" : line.StartsWith("QUIT") ? "221 bye" : "250 ok");
                if (line.StartsWith("QUIT")) break;
            }
            return message;
        }

        public void Dispose() => _listener.Stop();
    }
}
