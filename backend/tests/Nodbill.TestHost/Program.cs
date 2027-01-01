using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Nodbill.Api;
using Nodbill.Api.Authorization;
using Nodbill.Api.Middleware;
using Nodbill.Application.Abstractions.Messaging;
using Nodbill.Application.Abstractions.Storage;
using Nodbill.Contracts.Users;
using Nodbill.Infrastructure;
using Nodbill.TestHost;

// The real API with test people instead of Entra. It must never be deployed, so it only listens on this computer.
var builder = WebApplication.CreateBuilder(args);
if (!builder.Environment.IsEnvironment("Testing")) throw new InvalidOperationException("The test host runs only with ASPNETCORE_ENVIRONMENT=Testing.");
builder.WebHost.ConfigureKestrel(o => o.ListenLocalhost(builder.Configuration.GetValue("Port", 5081)));
builder.Configuration["App:PublicOrigin"] ??= "http://localhost:5174";

builder.AddNodbill();
var signIn = new TestSignIn();
builder.Services.AddSingleton(signIn);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = TestSignIn.Issuer, ValidAudience = TestSignIn.Audience, IssuerSigningKey = signIn.PublicKey, ClockSkew = TimeSpan.FromSeconds(30),
    };
});
builder.Services.AddAccessPolicy(TestSignIn.TenantId);
builder.Services.AddSingleton(new SignInConfigResponse("test", null, null, null));
builder.Services.AddSingleton<TestInbox>();
builder.Services.Replace(ServiceDescriptor.Singleton<IInvitationSender>(s => s.GetRequiredService<TestInbox>()));
builder.Services.AddSingleton<TestFiles>();
builder.Services.Replace(ServiceDescriptor.Singleton<IFileStore>(s => s.GetRequiredService<TestFiles>()));

var app = builder.Build();
// The same steps as the product's Program.cs, without Swagger.
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UsePrivateResponses();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseUserContext();
app.MapNodbill();
var test = app.MapGroup("/api/test").AllowAnonymous();
test.MapGet("/people", () => TestSignIn.People.Select(p => new { p.Key, p.Name, p.Email, p.About }));
test.MapPost("/token/{key}", (string key) => TestSignIn.People.SingleOrDefault(p => p.Key == key) is { } person
    ? Results.Ok(new { token = signIn.CreateToken(person) }) : Results.NotFound());
test.MapGet("/inbox", (TestInbox inbox) => inbox.Emails);
test.MapGet("/notifications", (TestInbox inbox) => inbox.Notifications);

// "--fresh true" starts with a new sample database. The name check keeps it away from any other database.
if (app.Configuration.GetValue<bool>("fresh"))
{
    await using var db = DependencyInjection.OwnerDb(app.Configuration);
    if (!db.Database.GetDbConnection().Database.StartsWith("nodbill_test", StringComparison.Ordinal)) throw new InvalidOperationException("Only a nodbill_test database can be reset.");
    await db.Database.EnsureDeletedAsync();
    await db.Database.MigrateAsync();
    await Seed.RunAsync(db);
}
app.Run();
